using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using ClaudeUsageTray.Models;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ClaudeUsageTray.Services;

/// <summary>
/// Claude Console(platform.claude.com)의 프로모션 크레딧을 앱 전용 웹 세션으로 읽는다(#354).
/// </summary>
/// <remarks>
/// Console API 는 Claude Code OAuth 토큰을 받지 않는다(403 <c>oauth_token_not_accepted</c>, 2026-11-27 실측).
/// 그래서 <see cref="OpenCodeWebUsageService"/> 와 같이 앱 전용 WebView2 에서 사용자가 직접 로그인하고, 그
/// platform.claude.com 문서 안에서 <c>fetch</c> 로 부른다 — 쿠키는 WebView2 데이터 폴더 밖으로 나가지 않고,
/// 브라우저 프로필은 읽지 않는다. 이 PC 에서 연결한 적이 없으면 WebView2 를 만들지 않는다.
/// </remarks>
public sealed class ClaudeConsoleCreditService : IDisposable
{
    internal static readonly Uri BillingUri = new("https://platform.claude.com/settings/billing");
    /// <summary>자동 조회가 여는 문서 — 스크립트 없는 JSON 이라 SPA 처럼 문서를 갈아치우지 않는다(비로그인이면 403 JSON).</summary>
    internal static readonly Uri OrganizationsUri = new("https://platform.claude.com/api/organizations");
    internal const string OrganizationsPath = "/api/organizations";
    /// <summary>Console 이 세션 없는 요청에 주는 오류 코드. 이것만 로그아웃으로 본다(Cloudflare 403 등과 구별).</summary>
    internal const string SessionInvalidCode = "account_session_invalid";
    private const string ApiCapability = "api";
    private const int MaxOrgsToProbe = 10;
    private const int MaxUnavailableBackoffSteps = 5;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SignedOutRetryDelay = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan FetchTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SignInPollInterval = TimeSpan.FromSeconds(2);
    /// <summary>이메일 코드 로그인은 메일을 열고 오는 시간이 든다.</summary>
    private static readonly TimeSpan SignInTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BackgroundReadTimeout = TimeSpan.FromSeconds(20);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _dataRoot;
    private readonly string _orgIdPath;
    private readonly WebDocumentFetcher _fetcher = new(IsConsoleOrigin, FetchTimeout, "Claude Console");
    private Window? _window;
    private WebView2? _webView;
    private bool _allowClose;
    private volatile bool _disposed;
    private CancellationTokenSource? _activeRead;
    private ClaudeConsoleReadResult? _cached;
    private DateTimeOffset _cacheExpiresAt;
    private DateTimeOffset _retryAfter;
    private ClaudeConsoleReadResult _lastFailure = ClaudeConsoleReadResult.Unavailable;
    private int _consecutiveUnavailable;
    private string? _orgId;
    private static readonly TimeSpan KeyCostCacheDuration = TimeSpan.FromMinutes(5);
    /// <summary>한 번에 따라갈 비용 페이지 수(#384). 한 페이지가 5,000줄이라 실제로는 거의 한 페이지다.</summary>
    internal const int MaxKeyCostPages = 10;
    private ConsoleKeyCostResult? _keyCosts;
    private DateTimeOffset _keyCostsExpiresAt;

    public string? LastError { get; private set; }

    /// <summary>이 PC 에서 크레딧을 실제로 읽어 조직을 저장해 둔 적이 있는가 — 없으면 자동 조회를 하지 않는다.</summary>
    public bool HasSavedSession => _orgId != null;

    public ClaudeConsoleCreditService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ClaudeUsageTray", "ClaudeConsoleSession"))
    {
    }

    internal ClaudeConsoleCreditService(string dataRoot)
    {
        _dataRoot = dataRoot;
        _orgIdPath = Path.Combine(dataRoot, "console-org.txt");
        _orgId = ReadOrgId(_orgIdPath);
    }

    public async Task<ClaudeConsoleReadResult> TryGetCreditsAsync(bool interactive = false)
    {
        if (!interactive && !HasSavedSession) return ClaudeConsoleReadResult.NotConnected;
        var now = DateTimeOffset.Now;
        if (!interactive && _cached != null && now < _cacheExpiresAt) return _cached;
        if (!interactive && now < _retryAfter) return _lastFailure;

        await _gate.WaitAsync();
        try
        {
            now = DateTimeOffset.Now;
            if (!interactive && _cached != null && now < _cacheExpiresAt) return _cached;
            if (!interactive && now < _retryAfter) return _lastFailure;

            LastError = null;
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher == null) return ClaudeConsoleReadResult.Unavailable;

            var result = await dispatcher.InvokeAsync(() => NavigateAsync(interactive)).Task.Unwrap();
            if (result.State == ClaudeConsoleSessionState.Ok)
            {
                _cached = result;
                _cacheExpiresAt = DateTimeOffset.Now.Add(CacheDuration);
                _retryAfter = default;
                _consecutiveUnavailable = 0;
                return result;
            }
            return interactive ? result : RegisterFailure(result, DateTimeOffset.Now);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return interactive
                ? ClaudeConsoleReadResult.Unavailable
                : RegisterFailure(ClaudeConsoleReadResult.Unavailable, DateTimeOffset.Now);
        }
        finally
        {
            if (!_disposed) _gate.Release();
        }
    }

    /// <summary>
    /// 연결을 끊는다 — 저장한 조직과 앱 전용 세션 쿠키를 지운다. 브라우저의 Console 로그인에는 영향이 없다.
    /// </summary>
    public async Task DisconnectAsync()
    {
        await _gate.WaitAsync();
        try
        {
            _orgId = null;
            _cached = null;
            _keyCosts = null;
            LastError = null;
            _cacheExpiresAt = default;
            _retryAfter = default;
            _consecutiveUnavailable = 0;
            _lastFailure = ClaudeConsoleReadResult.Unavailable;
            try
            {
                if (File.Exists(_orgIdPath)) File.Delete(_orgIdPath);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning($"Claude Console organization file could not be removed: {ex.Message}");
            }

            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            var cleared = dispatcher != null && await dispatcher.InvokeAsync(() =>
            {
                if (_webView?.CoreWebView2 is not { } core) return false;
                core.CookieManager.DeleteAllCookies();
                return true;
            });
            // 이번 실행에서 WebView2 를 만든 적이 없으면 폴더가 잠겨 있지 않다 — 세션 데이터를 통째로 지운다.
            if (!cleared) TryDeleteDirectory(_dataRoot);
        }
        finally
        {
            if (!_disposed) _gate.Release();
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Claude Console session folder could not be removed: {ex.Message}");
        }
    }

    /// <summary>
    /// 이번 달(UTC 월초~지금) API 키별 비용(#382) — Console 키 목록의 '비용' 칸(<c>range=mtd</c>)과 같은 값.
    /// 크레딧 차감 내역이 아니다: 크레딧 지급 이후 키별 비용 합계($11.50)와 실제 차감($3.84)이 맞지 않았다(2026-12-10 실측).
    /// 사용자가 창을 열 때만 부르고 5분 들고 있는다. 연결하지 않은 PC 에서는 WebView2 를 만들지 않는다.
    /// </summary>
    public async Task<ConsoleKeyCostResult> TryGetMonthlyKeyCostsAsync()
    {
        if (!HasSavedSession) return ConsoleKeyCostResult.NotConnected;
        if (_keyCosts is { } cached && DateTimeOffset.Now < _keyCostsExpiresAt) return cached;

        await _gate.WaitAsync();
        try
        {
            if (_keyCosts is { } again && DateTimeOffset.Now < _keyCostsExpiresAt) return again;
            if (_orgId is not { } orgId) return ConsoleKeyCostResult.NotConnected;
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher == null) return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed("no dispatcher"));

            var result = await dispatcher.InvokeAsync(() => ReadKeyCostsAsync(orgId)).Task.Unwrap();
            // 일부만 읽은 결과는 들고 있지 않는다 — 창을 다시 열면 다시 읽는다.
            if (result is { State: ClaudeConsoleSessionState.Ok, Report.Incomplete: false })
            {
                _keyCosts = result;
                _keyCostsExpiresAt = DateTimeOffset.Now.Add(KeyCostCacheDuration);
            }
            return result;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Claude Console key costs could not be read: {ex.Message}");
            return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed(ex.GetType().Name));
        }
        finally
        {
            if (!_disposed) _gate.Release();
        }
    }

    private async Task<ConsoleKeyCostResult> ReadKeyCostsAsync(string orgId)
    {
        await EnsureWebViewAsync(interactive: false);
        if (_window == null || _webView?.CoreWebView2 == null)
            return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed("no web view"));

        using var cts = new CancellationTokenSource(BackgroundReadTimeout);
        _activeRead = cts;
        try
        {
            if (await OpenDocumentAsync(OrganizationsUri, cts.Token) is { } openError)
                return ConsoleKeyCostResult.Failed(openError);
            return await ReadKeyCostPagesAsync(
                path => FetchAsync(path, cts.Token, KeyCostHeaders(orgId)),
                () => FetchAsync(OrganizationsPath, cts.Token),
                KeyCostsPath(DateTimeOffset.UtcNow));
        }
        catch (OperationCanceledException)
        {
            return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed("timeout"));
        }
        finally
        {
            _activeRead = null;
            _fetcher.AbandonPending();
            if (_window is { IsVisible: true } window) window.Hide();
        }
    }

    /// <summary>
    /// Input : 비용 경로를 부르는 함수, 조직 목록을 부르는 함수, 첫 페이지 경로
    /// Output: 모든 페이지를 합친 키별 비용, 또는 로그아웃·실패
    /// 핵심 로직: 첫 페이지가 거절되면 조직 목록으로 로그아웃인지 가른다 — 이 API 는 세션이 풀려도 "Credential is invalid." 로만
    ///           답한다. 세션이 유효하면 Console 이 요청 형식을 바꾼 것으로 보고 따로 안내한다(#384).
    ///           뒤 페이지(<c>next_page</c> → <c>page</c>)를 다 읽지 못하면 읽은 만큼 보이되 <see cref="ConsoleKeyCostReport.Incomplete"/> 로 알린다.
    /// </summary>
    internal static async Task<ConsoleKeyCostResult> ReadKeyCostPagesAsync(
        Func<string, Task<ConsoleResponse>> fetchCosts, Func<Task<ConsoleResponse>> fetchOrganizations, string firstPath)
    {
        var first = await fetchCosts(firstPath);
        if (first.Status is 401 or 403)
        {
            var orgs = await fetchOrganizations();
            if (IsSessionInvalid(orgs)) return ConsoleKeyCostResult.SignedOut;
            // 403 은 비용을 볼 권한이 없는 것일 수 있어 형식 변화로 단정하지 않는다.
            if (first.Status == 401 && orgs.Status == 200) return RequestOutdated(first);
        }
        // 모르는 버전·베타 값은 400 으로 거절된다.
        if (first.Status == 400) return RequestOutdated(first);
        if (first.Status != 200)
            return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed(
                first.Status == 0 ? "no response" : $"HTTP {first.Status}"));

        var bodies = new List<string> { first.Body };
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? stopped = null;
        var next = ReadNextPage(first.Body);
        while (next.HasMore)
        {
            if (next.Cursor is not { } cursor) stopped = "next_page 없음";
            else if (!seen.Add(cursor)) stopped = "같은 next_page 가 되풀이됨";
            else if (bodies.Count >= MaxKeyCostPages) stopped = $"{MaxKeyCostPages}페이지를 넘음";
            if (stopped != null) break;

            var response = await fetchCosts($"{firstPath}&page={Uri.EscapeDataString(next.Cursor!)}");
            if (response.Status != 200 || !TryParseKeyCosts(response.Body, out _))
            {
                stopped = response.Status == 200 ? "읽을 수 없는 응답" : $"HTTP {response.Status}";
                break;
            }
            bodies.Add(response.Body);
            next = ReadNextPage(response.Body);
        }

        if (!TryParseKeyCosts(bodies, out var report))
        {
            DiagnosticLog.Once("console-key-costs-format",
                $"Console analytics/cost: 키별 비용을 읽지 못함 — 최상위 키: {TopLevelKeys(first.Body)} (#382).");
            return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed("unexpected format"));
        }
        if (stopped != null)
            DiagnosticLog.Once("console-key-costs-pages:" + stopped,
                $"Console analytics/cost: {bodies.Count}페이지까지만 읽음 — {stopped} (#384).");
        return ConsoleKeyCostResult.Ok(report! with { Incomplete = stopped != null });
    }

    private static ConsoleKeyCostResult RequestOutdated(ConsoleResponse response)
    {
        DiagnosticLog.Once("console-key-costs-request",
            $"Console analytics/cost: 로그인은 유효한데 HTTP {response.Status}({ErrorType(response.Body)}) — 요청 형식이 바뀐 것으로 보임. " +
            $"보낸 값 anthropic-version {KeyCostVersion}, anthropic-beta {KeyCostBeta} (#384).");
        return ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsRequestOutdated);
    }

    /// <summary>오류 응답의 <c>error.type</c> — 진단 로그용. 본문 문구는 남기지 않는다.</summary>
    private static string ErrorType(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "본문 없음";
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
                ? ReadString(error, "type") ?? "종류 없음"
                : "종류 없음";
        }
        catch (JsonException)
        {
            return "JSON 아님";
        }
    }

    /// <summary>다음 페이지 표시. <c>has_more</c> 가 참이 아니면 마지막 페이지다.</summary>
    private static (bool HasMore, string? Cursor) ReadNextPage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return (false, null);
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("has_more", out var more) || more.ValueKind != JsonValueKind.True)
                return (false, null);
            var cursor = ReadString(root, "next_page");
            return (true, string.IsNullOrWhiteSpace(cursor) ? null : cursor);
        }
        catch (JsonException)
        {
            return (false, null);
        }
    }

    /// <summary>이번 달 키별 비용 경로 — Console 비용 화면이 부르는 것과 같은 범위(월초 0시 ~ 내일 0시, UTC).</summary>
    internal static string KeyCostsPath(DateTimeOffset nowUtc)
    {
        var utc = nowUtc.ToUniversalTime();
        var start = new DateTimeOffset(utc.Year, utc.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(utc.Year, utc.Month, utc.Day, 0, 0, 0, TimeSpan.Zero).AddDays(1);
        static string Iso(DateTimeOffset value) =>
            Uri.EscapeDataString(value.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
        return $"/v1/organizations/analytics/cost?starting_at={Iso(start)}&ending_at={Iso(end)}&group_by%5B%5D=api_key_id&limit=5000";
    }

    /// <summary>
    /// 이 API 가 요구하는 헤더(2026-12-10 실측) — 하나라도 빠지면 401 <c>Credential is invalid.</c>.
    /// 버전·베타 값은 Console 웹이 보내는 값 그대로다. 바뀌면 이 두 줄만 고친다.
    /// </summary>
    private const string KeyCostVersion = "2026-10-21";
    private const string KeyCostBeta = "analytics-usage-cost-2026-08-24";

    internal static IReadOnlyDictionary<string, string> KeyCostHeaders(string orgId) => new Dictionary<string, string>
    {
        ["anthropic-version"] = KeyCostVersion,
        ["anthropic-beta"] = KeyCostBeta,
        ["x-organization-uuid"] = orgId,
    };

    /// <summary>
    /// <c>analytics/cost</c> 응답을 키별로 합친다. <c>cost.amount</c> 는 센트 단위 소수 문자열("2762.493600" = $27.62).
    /// 키에 묶이지 않은 비용(<c>api_key_id</c> null)은 0 이 아닐 때만 한 줄로 남긴다. 다른 통화 행은 넣지 않는다.
    /// </summary>
    internal static bool TryParseKeyCosts(string? json, out ConsoleKeyCostReport? report) =>
        TryParseKeyCosts([json], out report);

    /// <summary>여러 페이지를 한 번에 합친다(#384) — 같은 키가 두 페이지에 걸치면 더한다. 한 페이지라도 읽을 수 없으면 false.</summary>
    internal static bool TryParseKeyCosts(IReadOnlyList<string?> pages, out ConsoleKeyCostReport? report)
    {
        report = null;
        try
        {
            string? currency = null;
            DateTimeOffset? refreshedAt = null;
            var keys = new Dictionary<string, (string? Id, string? Name, decimal Amount, long? Requests)>(StringComparer.Ordinal);
            foreach (var json in pages)
            {
                if (string.IsNullOrWhiteSpace(json)) return false;
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object
                    || !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                    return false;
                refreshedAt ??= ReadDate(root, "data_refreshed_at");

                foreach (var row in data.EnumerateArray())
                {
                    if (row.ValueKind != JsonValueKind.Object
                        || !row.TryGetProperty("cost", out var cost) || cost.ValueKind != JsonValueKind.Object
                        || ReadDecimal(cost, "amount") is not { } amount)
                        continue;
                    var rowCurrency = ReadString(cost, "currency")?.Trim().ToUpperInvariant();
                    if (string.IsNullOrEmpty(rowCurrency)) continue;
                    if (currency != null && currency != rowCurrency) continue;
                    currency = rowCurrency;

                    string? id = null, name = null;
                    if (row.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.Object)
                    {
                        id = ReadString(group, "api_key_id");
                        name = ReadString(group, "api_key_name");
                    }
                    var requests = ReadLong(cost, "requests");
                    var slot = id ?? "";
                    keys[slot] = keys.TryGetValue(slot, out var seen)
                        ? (id, seen.Name ?? name, seen.Amount + amount, Add(seen.Requests, requests))
                        : (id, name, amount, requests);
                }
            }

            var list = keys.Values
                .Where(k => k.Id != null || k.Amount != 0)
                .Select(k => new ConsoleKeyCost(k.Id, k.Name, k.Amount, k.Requests))
                .OrderByDescending(k => k.AmountMinor)
                .ThenBy(k => k.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            report = new ConsoleKeyCostReport(list, currency ?? "USD", refreshedAt);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }

        static long? Add(long? a, long? b) => a is null && b is null ? null : (a ?? 0) + (b ?? 0);
    }

    private static decimal? ReadDecimal(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number)) return number;
        return value.ValueKind == JsonValueKind.String
               && decimal.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private ClaudeConsoleReadResult RegisterFailure(ClaudeConsoleReadResult result, DateTimeOffset now)
    {
        if (result.State is not (ClaudeConsoleSessionState.SignedOut or ClaudeConsoleSessionState.Unavailable))
            result = ClaudeConsoleReadResult.Unavailable;
        _consecutiveUnavailable = result.State == ClaudeConsoleSessionState.Unavailable
            ? Math.Min(_consecutiveUnavailable + 1, MaxUnavailableBackoffSteps)
            : 0;
        _retryAfter = now.Add(RetryDelayFor(result.State, _consecutiveUnavailable));
        // 세션은 멀쩡한데 잠깐 못 읽었으면, 아직 유효한 직전 값을 계속 보여 준다(크레딧은 천천히 바뀐다).
        if (result.State == ClaudeConsoleSessionState.Unavailable && _cached != null)
        {
            _lastFailure = _cached;
            return _cached;
        }
        _cached = null;
        _lastFailure = result;
        return result;
    }

    internal static TimeSpan RetryDelayFor(ClaudeConsoleSessionState state, int consecutiveUnavailable) =>
        state == ClaudeConsoleSessionState.Unavailable
            ? TimeSpan.FromMinutes(1 << Math.Clamp(consecutiveUnavailable - 1, 0, MaxUnavailableBackoffSteps - 1))
            : SignedOutRetryDelay;

    private async Task<ClaudeConsoleReadResult> NavigateAsync(bool interactive)
    {
        await EnsureWebViewAsync(interactive);
        if (_window == null || _webView?.CoreWebView2 == null) return ClaudeConsoleReadResult.Unavailable;

        if (interactive) WebDocumentFetcher.ShowLoginWindow(_window);

        using var cts = new CancellationTokenSource(interactive ? SignInTimeout : BackgroundReadTimeout);
        _activeRead = cts;
        try
        {
            return interactive
                ? await WaitForSignInAsync(cts.Token)
                : await ReadOnceAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            if (!interactive) LastError ??= Loc.ConsoleCreditsReadTimedOut;
            return ClaudeConsoleReadResult.Unavailable;
        }
        finally
        {
            _activeRead = null;
            _fetcher.AbandonPending();
            if (_window is { IsVisible: true } window) window.Hide();
        }
    }

    private async Task<ClaudeConsoleReadResult> ReadOnceAsync(CancellationToken cancellationToken)
    {
        if (await OpenDocumentAsync(OrganizationsUri, cancellationToken) is { } openError)
        {
            LastError = openError;
            return ClaudeConsoleReadResult.Unavailable;
        }
        return Finish(await ReadCreditsAsync(path => FetchAsync(path, cancellationToken), _orgId, DateTimeOffset.Now));
    }

    /// <summary>
    /// 로그인 창 — Console 결제 화면을 보여 주고, 사용자가 로그인을 마칠 때까지 같은 문서 안에서 주기적으로 읽어 본다.
    /// Google 같은 로그인 공급자 페이지에 있는 동안은 묻지 않는다.
    /// </summary>
    private async Task<ClaudeConsoleReadResult> WaitForSignInAsync(CancellationToken cancellationToken)
    {
        _webView!.CoreWebView2.Navigate(BillingUri.AbsoluteUri);
        while (true)
        {
            await Task.Delay(SignInPollInterval, cancellationToken);
            if (!IsConsoleOrigin(_webView.CoreWebView2.Source)) continue;

            var outcome = await ReadCreditsAsync(path => FetchAsync(path, cancellationToken), _orgId, DateTimeOffset.Now);
            if (outcome.State == ClaudeConsoleSessionState.Ok) return Finish(outcome);
        }
    }

    private ClaudeConsoleReadResult Finish(CreditReadOutcome outcome)
    {
        if (outcome.State == ClaudeConsoleSessionState.Ok && outcome.OrgId is { } orgId && orgId != _orgId)
        {
            _orgId = orgId;
            _keyCosts = null;
            WriteOrgId(_orgIdPath, orgId);
        }
        LastError = outcome.Error;
        return new ClaudeConsoleReadResult(outcome.State, outcome.Credits);
    }

    /// <summary>
    /// 저장한 조직의 크레딧을 먼저 묻고, 안 되면 조직 목록에서 <c>api</c> 기능이 있는 조직을 찾는다.
    /// 로그아웃 판정은 조직 목록이 <see cref="SessionInvalidCode"/> 로 거절할 때만 한다 — 특정 조직의 403 은
    /// 권한 문제(claude.ai 구독 조직은 403)일 수 있다.
    /// </summary>
    internal static async Task<CreditReadOutcome> ReadCreditsAsync(
        Func<string, Task<ConsoleResponse>> fetch, string? savedOrgId, DateTimeOffset now)
    {
        var tried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // 프로모션 크레딧이 없는 조직(팀 API 조직 등)은 다른 조직을 다 본 뒤에만 쓴다(PR #355 리뷰) — 먼저 만났다고
        // 멈추면 그 조직이 저장돼, Max 크레딧이 있는 개인 조직을 영영 묻지 않는다.
        CreditReadOutcome? empty = null;
        string? failure = null;
        if (savedOrgId != null)
        {
            var saved = await fetch(CreditsPath(savedOrgId));
            if (saved.Status == 200 && TryParseCredits(saved.Body, now, out var credits))
            {
                if (credits != null) return CreditReadOutcome.Ok(credits, savedOrgId);
                empty = CreditReadOutcome.Ok(null, savedOrgId);
            }
            else if (saved.Status == 200)
            {
                failure = DescribeUnreadable(saved.Body);
            }
            if (saved.Status != 0 && saved.Status < 500) tried.Add(savedOrgId);
        }

        var orgs = await fetch(OrganizationsPath);
        if (IsSessionInvalid(orgs)) return CreditReadOutcome.SignedOut;
        if (orgs.Status != 200) return empty ?? CreditReadOutcome.Failed(Describe(orgs.Status));

        foreach (var orgId in ParseApiOrganizationIds(orgs.Body))
        {
            if (!tried.Add(orgId)) continue;
            if (tried.Count > MaxOrgsToProbe) break;
            var response = await fetch(CreditsPath(orgId));
            if (response.Status == 200 && TryParseCredits(response.Body, now, out var credits))
            {
                if (credits != null) return CreditReadOutcome.Ok(credits, orgId);
                empty ??= CreditReadOutcome.Ok(null, orgId);
                continue;
            }
            failure ??= response.Status == 200 ? DescribeUnreadable(response.Body) : Describe(response.Status);
        }
        return empty ?? CreditReadOutcome.Failed(failure ?? Loc.ConsoleCreditsNoApiOrganization);
    }

    internal static string CreditsPath(string orgId) => $"/api/organizations/{orgId}/prepaid/credits";

    private static bool IsSessionInvalid(ConsoleResponse response) =>
        response.Status is 401 or 403 && response.Body.Contains(SessionInvalidCode, StringComparison.Ordinal);

    private static string Describe(int status) =>
        Loc.ConsoleCreditsReadFailed(status == 0 ? "no response" : $"HTTP {status}");

    /// <summary>
    /// 200 인데 <see cref="TryParseCredits"/> 가 읽지 못한 응답 — Console 응답 형식이 바뀐 것이다(#356). 예전에는 "HTTP 200" 으로
    /// 보였고, 저장한 조직에서만 나면 "API 조직 없음" 으로 잘못 안내됐다. 진단 로그에는 최상위 키 이름만 남긴다(금액·ID 는 남기지 않는다).
    /// </summary>
    internal static string DescribeUnreadable(string? body)
    {
        DiagnosticLog.Once("console-credits-format",
            $"Console prepaid/credits: promo_tranches 를 읽지 못함 — 최상위 키: {TopLevelKeys(body)} (#356).");
        return Loc.ConsoleCreditsReadFailed("unexpected format");
    }

    private static string TopLevelKeys(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "(empty)";
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? string.Join(",", document.RootElement.EnumerateObject().Select(p => p.Name).Take(20))
                : $"({document.RootElement.ValueKind})";
        }
        catch (JsonException)
        {
            return "(not json)";
        }
    }

    /// <summary>조직 목록에서 API 를 쓰는 조직(<c>capabilities</c> 에 <c>api</c>)의 UUID — Console 크레딧은 거기에만 있다.</summary>
    internal static IReadOnlyList<string> ParseApiOrganizationIds(string? json)
    {
        var ids = new List<string>();
        if (string.IsNullOrWhiteSpace(json)) return ids;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array) return ids;
            foreach (var org in document.RootElement.EnumerateArray())
            {
                if (org.ValueKind != JsonValueKind.Object
                    || !org.TryGetProperty("uuid", out var uuid) || uuid.ValueKind != JsonValueKind.String
                    || uuid.GetString() is not { } id || !IsValidOrgId(id)
                    || !org.TryGetProperty("capabilities", out var caps) || caps.ValueKind != JsonValueKind.Array)
                    continue;
                if (caps.EnumerateArray().Any(c => c.ValueKind == JsonValueKind.String && c.GetString() == ApiCapability)
                    && !ids.Contains(id, StringComparer.OrdinalIgnoreCase))
                    ids.Add(id);
            }
        }
        catch (JsonException)
        {
        }
        return ids;
    }

    /// <summary>
    /// <c>prepaid/credits</c> 의 <c>promo_tranches</c> 를 합친다 — 잔액·지급액은 만료되지 않은 같은 통화 항목의 합,
    /// 만료일은 잔액이 남은 항목 중 가장 이른 날, 지급 시각은 그 항목의 <c>granted_at</c>(시간선, #359). 프로모션 크레딧이 없으면 <paramref name="credits"/> 는 null(읽기는 성공).
    /// 합친 항목들의 지급→만료 기간이 서로 다르면 지급 시각은 null — 막대는 모든 항목 합계의 쓴 비율인데 시간선은 한 항목의 기간이라
    /// 둘을 비교한 페이스가 틀린다(#361). 시간선만 숨고 만료일 문구는 그대로 보인다.
    /// 구매한 크레딧(<c>tranches</c>)은 넣지 않는다 — Max 구독에 딸린 크레딧을 보려는 기능이다.
    /// </summary>
    internal static bool TryParseCredits(string? json, DateTimeOffset now, out ClaudeConsoleCredits? credits)
    {
        credits = null;
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;
            if (!root.TryGetProperty("promo_tranches", out var tranches)) return false;
            if (tranches.ValueKind == JsonValueKind.Null) return true;
            if (tranches.ValueKind != JsonValueKind.Array) return false;

            string? currency = null;
            int? exponent = null;
            long remaining = 0, granted = 0;
            DateTimeOffset? expiresAt = null, grantedAt = null;
            (DateTimeOffset? Granted, DateTimeOffset? Expires)? firstWindow = null;
            var mixedWindows = false;
            foreach (var tranche in tranches.EnumerateArray())
            {
                if (tranche.ValueKind != JsonValueKind.Object) continue;
                var expiry = ReadDate(tranche, "expires_at");
                if (expiry is { } e && e <= now) continue;
                var trancheCurrency = ReadString(tranche, "currency")?.Trim().ToUpperInvariant();
                if (string.IsNullOrEmpty(trancheCurrency)) continue;
                if (currency != null && currency != trancheCurrency) continue;
                if (ReadLong(tranche, "remaining_amount_minor_units") is not { } left || left < 0
                    || ReadLong(tranche, "granted_amount_minor_units") is not { } given || given <= 0)
                    continue;

                currency = trancheCurrency;
                exponent ??= ReadExponent(tranche);
                var window = (ReadDate(tranche, "granted_at"), expiry);
                if (firstWindow == null) firstWindow = window;
                else if (firstWindow.Value != window) mixedWindows = true;
                remaining += left;
                granted += given;
                if (left > 0 && expiry is { } until && (expiresAt == null || until < expiresAt))
                {
                    expiresAt = until;
                    grantedAt = ReadDate(tranche, "granted_at");
                }
            }

            if (currency != null)
                credits = new ClaudeConsoleCredits(remaining, granted, exponent ?? 2, currency, expiresAt, mixedWindows ? null : grantedAt)
                {
                    ReadAtUtc = now.ToUniversalTime(),
                };
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary><c>remaining.credits.exponent</c> 또는 <c>granted.credits.exponent</c>. 없으면 null(호출부가 2).</summary>
    private static int? ReadExponent(JsonElement tranche)
    {
        foreach (var name in new[] { "remaining", "granted" })
        {
            if (tranche.TryGetProperty(name, out var amount) && amount.ValueKind == JsonValueKind.Object
                && amount.TryGetProperty("credits", out var creditsAmount) && creditsAmount.ValueKind == JsonValueKind.Object
                // TryGetInt32 는 숫자가 아닌 값(null·문자열)에서 예외를 던진다 — 그러면 크레딧 읽기 전체가 실패한다(#86).
                && JsonNumber.TryReadInt32(creditsAmount, "exponent", out var value)
                && value is >= 0 and <= 6)
                return value;
        }
        return null;
    }

    private static long? ReadLong(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var n)
            ? n
            : null;

    private static string? ReadString(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static DateTimeOffset? ReadDate(JsonElement parent, string name) =>
        ReadString(parent, name) is { } text
        && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed.ToLocalTime()
            : null;

    /// <summary>
    /// 숨은 WebView2 에 문서를 열고 탐색 완료를 기다린다. 응답 코드조차 없을 때만 실패(네트워크 미준비 등) — 실패 이유 문구, 성공이면 null.
    /// <see cref="LastError"/> 는 건드리지 않는다(키별 비용 창의 실패가 크레딧 상태 문구를 바꾸지 않게).
    /// </summary>
    private async Task<string?> OpenDocumentAsync(Uri uri, CancellationToken cancellationToken)
    {
        var core = _webView!.CoreWebView2;
        var args = await WebDocumentFetcher.NavigateAsync(core, uri, cancellationToken);
        if (args.HttpStatusCode == 0) return Loc.ConsoleCreditsReadFailed(args.WebErrorStatus.ToString());
        if (!IsConsoleOrigin(core.Source)) return Loc.ConsoleCreditsReadFailed("unexpected page");
        return null;
    }

    /// <summary>지금 열린 platform.claude.com 문서 안에서 API 하나를 부른다. 응답을 못 받으면 상태 0.</summary>
    private Task<ConsoleResponse> FetchAsync(
        string path, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? headers = null) =>
        _fetcher.FetchAsync(_webView?.CoreWebView2,
            id => BuildFetchScript(id, "https://platform.claude.com" + path, headers), cancellationToken);

    /// <summary>
    /// 문서 안에서 실행할 fetch. 오류 응답도 본문 앞부분을 돌려준다 — 로그아웃(<see cref="SessionInvalidCode"/>)과
    /// 다른 403 을 가르기 위해서다. 주소는 절대 경로라 다른 사이트 문서에서 실행돼도 쿠키 없는 교차 출처 요청으로 끝난다.
    /// </summary>
    internal static string BuildFetchScript(string id, string url, IReadOnlyDictionary<string, string>? headers = null) => $$"""
        (() => {
          const id = {{JsonSerializer.Serialize(id)}};
          const post = (status, body) => {
            try { window.chrome.webview.postMessage(JSON.stringify({ id, status, body })); } catch (_) { }
          };
          fetch({{JsonSerializer.Serialize(url)}}, {
            credentials: "same-origin",
            cache: "no-store",
            headers: {{JsonSerializer.Serialize(MergeHeaders(headers))}},
            signal: AbortSignal.timeout({{(int)FetchTimeout.TotalMilliseconds}})
          })
            .then(r => r.text().then(body => post(r.status, r.status === 200 ? body : body.slice(0, 2000))))
            .catch(() => post(0, ""));
        })();
        """;

    /// <summary>항상 보내는 <c>Accept</c> 에 호출부 헤더를 더한다(같은 이름이면 호출부 값).</summary>
    internal static Dictionary<string, string> MergeHeaders(IReadOnlyDictionary<string, string>? headers)
    {
        var merged = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Accept"] = "application/json" };
        if (headers != null)
            foreach (var (name, value) in headers) merged[name] = value;
        return merged;
    }

    private async Task EnsureWebViewAsync(bool interactive)
    {
        if (_webView?.CoreWebView2 != null) return;

        Directory.CreateDirectory(_dataRoot);
        _webView = new WebView2();
        _window = new Window
        {
            Title = Loc.ConsoleCreditsLoginTitle,
            Width = 920,
            Height = 760,
            MinWidth = 640,
            MinHeight = 520,
            Content = _webView,
            ShowInTaskbar = interactive,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -32000,
            Top = -32000,
            Opacity = 0
        };
        _window.Closing += (_, args) =>
        {
            if (_allowClose) return;
            args.Cancel = true;
            _window.Hide();
            _activeRead?.Cancel();
        };

        // WPF WebView2 는 초기화에 프레젠테이션 소스가 필요하다 — 화면 밖에서 잠깐 띄웠다가 숨긴다.
        _window.Show();
        var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: _dataRoot);
        await _webView.EnsureCoreWebView2Async(environment);
        _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
        _webView.CoreWebView2.Settings.IsPasswordAutosaveEnabled = false;
        _webView.CoreWebView2.Settings.IsGeneralAutofillEnabled = false;
        WebViewHardening.Apply(_webView.CoreWebView2);
        _webView.CoreWebView2.WebMessageReceived += _fetcher.OnWebMessageReceived;
        if (!interactive) _window.Hide();
    }

    /// <summary>Console API 를 쿠키와 함께 부를 수 있는 문서인가 — https://platform.claude.com 기본 포트만.</summary>
    internal static bool IsConsoleOrigin(string? source) =>
        Uri.TryCreate(source, UriKind.Absolute, out var uri)
        && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
        && uri.Host.Equals("platform.claude.com", StringComparison.OrdinalIgnoreCase)
        && uri.IsDefaultPort;

    internal static bool IsValidOrgId(string? orgId) => Guid.TryParseExact(orgId, "D", out _);

    internal static string? ReadOrgId(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var orgId = reader.ReadToEnd().Trim();
            return IsValidOrgId(orgId) ? orgId : null;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Claude Console organization could not be read: {ex.Message}");
            return null;
        }
    }

    internal static void WriteOrgId(string path, string orgId)
    {
        if (!IsValidOrgId(orgId)) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            using (var writer = new StreamWriter(stream))
                writer.Write(orgId);
            File.Move(temp, path, true);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Claude Console organization could not be saved: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _gate.Dispose();
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.HasShutdownStarted) return;
        dispatcher.Invoke(() =>
        {
            _allowClose = true;
            _activeRead?.Cancel();
            _webView?.Dispose();
            _window?.Close();
            _webView = null;
            _window = null;
        });
    }
}

internal readonly record struct CreditReadOutcome(
    ClaudeConsoleSessionState State, ClaudeConsoleCredits? Credits, string? OrgId, string? Error)
{
    public static CreditReadOutcome SignedOut => new(ClaudeConsoleSessionState.SignedOut, null, null, null);
    public static CreditReadOutcome Ok(ClaudeConsoleCredits? credits, string orgId) =>
        new(ClaudeConsoleSessionState.Ok, credits, orgId, null);
    public static CreditReadOutcome Failed(string error) => new(ClaudeConsoleSessionState.Unavailable, null, null, error);
}
