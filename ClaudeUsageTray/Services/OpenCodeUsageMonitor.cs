using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Models;
using Microsoft.Data.Sqlite;

namespace ClaudeUsageTray.Services;

public class OpenCodeUsageMonitor
{
    private readonly string _dbPath;
    private readonly string _authPath;

    public OpenCodeUsageMonitor()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "share", "opencode", "opencode.db"))
    {
    }

    public OpenCodeUsageMonitor(string dbPath, string? authPath = null)
    {
        _dbPath = dbPath;
        _authPath = authPath ?? Path.Combine(Path.GetDirectoryName(dbPath) ?? "", "auth.json");
    }

    private string? _lastAuthDiagnostic;

    /// <summary>
    /// 로그인된 OpenCode 상품 키. 로그인 파일이 없거나 OpenCode 항목이 없으면 null.
    /// 파일은 있는데 OpenCode 항목을 못 찾았거나 읽지 못하면 진단 로그를 한 번 남긴다(#149) — 배지가 안 뜨는 이유가 "OpenCode 로
    /// 로그인하지 않음" 인지 "OpenCode 가 키 이름을 바꿈" 인지 로그의 항목 이름으로 가릴 수 있게. 같은 내용은 되풀이하지 않는다.
    /// </summary>
    public string? GetPlanProviderId()
    {
        var id = TryReadAuthProviderId(_authPath, out var diagnostic);
        if (diagnostic is not null && diagnostic != _lastAuthDiagnostic)
            System.Diagnostics.Trace.TraceWarning($"[OpenCode] {diagnostic}");
        _lastAuthDiagnostic = diagnostic;
        return id;
    }

    internal static string? TryReadAuthProviderId(string authPath) => TryReadAuthProviderId(authPath, out _);

    /// <summary>
    /// OpenCode 로그인 파일에서 <b>OpenCode 자체 상품</b>의 항목 키를 찾는다("opencode-go").
    /// 이 파일에는 사용자가 붙여 둔 다른 공급자(anthropic 등)의 키도 함께 들어 있으므로,
    /// 이름이 opencode 로 시작하는 항목만 본다. 값(API 키)은 읽지 않는다.
    /// </summary>
    /// <param name="diagnostic">
    /// 찾지 못한 이유(파일이 없으면 null — 로그인하지 않은 평범한 상태). 항목 이름(공급자 id)만 담고 값은 담지 않는다.
    /// </param>
    internal static string? TryReadAuthProviderId(string authPath, out string? diagnostic)
    {
        diagnostic = null;
        try
        {
            if (!File.Exists(authPath)) return null;

            using var stream = new FileStream(authPath, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                diagnostic = $"auth.json root is {doc.RootElement.ValueKind}, not an object — plan badge not shown";
                return null;
            }

            var names = new List<string>();
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                if (entry.Name.StartsWith("opencode", StringComparison.OrdinalIgnoreCase))
                    return entry.Name;
                names.Add(entry.Name);
            }
            diagnostic = names.Count == 0
                ? "auth.json has no entries — plan badge not shown"
                : $"auth.json has no opencode* entry (entries: {string.Join(", ", names.Take(10).Select(SafeEntryName))}) — plan badge not shown";
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            diagnostic = $"auth.json unreadable ({ex.GetType().Name}) — plan badge not shown";
            return null;
        }
    }

    /// <summary>항목 이름은 공급자 id 라 비밀이 아니지만, 이상한 파일에서 긴 값이 키 자리에 와도 로그에 통째로 남지 않게 줄인다.</summary>
    private static string SafeEntryName(string name) => name.Length <= 32 ? name : name[..32] + "…";

    public ProviderUsageSnapshot GetTodaySnapshot()
        => GetSnapshot(DateTimeOffset.Now);

    internal ProviderUsageSnapshot GetSnapshot(DateTimeOffset now)
    {
        var snapshot = new ProviderUsageSnapshot();

        if (!File.Exists(_dbPath))
        {
            snapshot.ErrorMessage = Loc.OpenCodeDbNotFound;
            return snapshot;
        }

        try
        {
            var localNow = now.LocalDateTime;
            var today = localNow.Date;
            var todayMs = new DateTimeOffset(today).ToUnixTimeMilliseconds();
            var tomorrowMs = new DateTimeOffset(today.AddDays(1)).ToUnixTimeMilliseconds();
            var fiveHoursMs = now.AddHours(-5).ToUnixTimeMilliseconds();
            var sevenDaysMs = now.AddDays(-7).ToUnixTimeMilliseconds();
            var monthStartMs = new DateTimeOffset(new DateTime(localNow.Year, localNow.Month, 1)).ToUnixTimeMilliseconds();
            var scanStartMs = Math.Min(sevenDaysMs, monthStartMs);

            long totalInput = 0, totalOutput = 0, totalCacheRead = 0, totalCacheWrite = 0;
            int requestCount = 0;
            var hourlyTokens = new long[24];
            var details = new OpenCodeUsageDetails();
            long latestLimitMs = 0;
            // 형식 변화 감지(#115): 읽은 assistant 행 수, tokens 가 있던 행 수, JSON 으로 못 읽은 행 수.
            int scannedRows = 0, rowsWithTokens = 0;
            var unreadableRows = new SkippedLines();

            var connStr = $"Data Source={_dbPath};Mode=ReadOnly;Cache=Shared";
            using var conn = new SqliteConnection(connStr);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT data, json_extract(data, '$.time.created') AS created_ms
                FROM message
                WHERE json_extract(data, '$.role') = 'assistant'
                  AND json_extract(data, '$.time.created') >= @scanStartMs
                  AND json_extract(data, '$.time.created') < @tomorrowMs
            ";
            cmd.Parameters.AddWithValue("@scanStartMs", scanStartMs);
            cmd.Parameters.AddWithValue("@tomorrowMs", tomorrowMs);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dataJson  = reader.GetString(0);
                var createdMs = reader.IsDBNull(1) ? 0L : reader.GetInt64(1);
                scannedRows++;

                try
                {
                    using var doc  = JsonDocument.Parse(dataJson);
                    var root = doc.RootElement;

                    DetectLimit(root, createdMs, ref latestLimitMs, details);
                    if (!root.TryGetProperty("tokens", out var tokensEl)) continue;
                    rowsWithTokens++;

                    // 숫자가 아닌 값(null 등)은 그 필드만 0 이다 — 예외로 행 전체를 빼지 않는다(#201).
                    JsonNumber.TryReadInt64(tokensEl, "input",  out var inp);
                    JsonNumber.TryReadInt64(tokensEl, "output", out var out_);
                    long cacheRead = 0, cacheWrite = 0;
                    if (tokensEl.ValueKind == JsonValueKind.Object && tokensEl.TryGetProperty("cache", out var cacheEl))
                    {
                        JsonNumber.TryReadInt64(cacheEl, "read",  out cacheRead);
                        JsonNumber.TryReadInt64(cacheEl, "write", out cacheWrite);
                    }

                    var totalTokens = inp + out_ + cacheRead + cacheWrite;
                    if (totalTokens == 0) continue;

                    JsonNumber.TryReadDecimal(root, "cost", out var cost);

                    AddPeriod(details.LastSevenDays, createdMs >= sevenDaysMs, totalTokens, cost);
                    AddPeriod(details.ThisMonth, createdMs >= monthStartMs, totalTokens, cost);
                    AddPeriod(details.LastFiveHours, createdMs >= fiveHoursMs, totalTokens, cost);

                    if (createdMs < todayMs) continue;

                    totalInput      += inp;
                    totalOutput     += out_;
                    totalCacheRead  += cacheRead;
                    totalCacheWrite += cacheWrite;
                    requestCount++;

                    if (createdMs > 0)
                    {
                        var hour = DateTimeOffset.FromUnixTimeMilliseconds(createdMs).LocalDateTime.Hour;
                        hourlyTokens[hour] += out_;
                    }
                }
                catch (Exception ex)
                {
                    // 깨진 행 하나는 건너뛴다 — 모든 행이 이렇다면 아래 형식 변화 판정이 잡고, 일부만이면 진단 로그에 남는다(#86).
                    unreadableRows.Add(ex);
                }
            }
            reader.Close();

            var formatProblem = DescribeFormatProblem(scannedRows, rowsWithTokens, unreadableRows.Count)
                ?? (scannedRows == 0 ? DescribeLatestMessageShape(conn) : null);
            if (formatProblem is null) unreadableRows.Report("OpenCode DB", "assistant 행");

            snapshot.TotalInputTokens      = totalInput;
            snapshot.TotalOutputTokens     = totalOutput;
            snapshot.TotalCacheReadTokens  = totalCacheRead;
            snapshot.TotalCacheWriteTokens = totalCacheWrite;
            snapshot.RequestCount = requestCount;
            snapshot.HourlyTokens = hourlyTokens;
            if (details.RetryAt is not { } retryAt || retryAt <= now)
            {
                details.LimitKind = null;
                details.RetryAt = null;
            }
            snapshot.OpenCodeDetails = details;
            snapshot.HasData      = requestCount > 0;
            snapshot.ErrorMessage = requestCount > 0 ? null
                : formatProblem != null ? ReportFormatProblem(formatProblem)
                : Loc.OpenCodeNoUsageToday;
            
            // OpenCode free/Zen limits are not exposed in the local database.
            // Never turn a recent local maximum into a provider quota.
            snapshot.ShortUsagePercent = 0;
            snapshot.IsLimited = details.LimitKind != null;
            snapshot.PlanType = "Local";
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 1)
        {
            // SQLITE_ERROR — "no such table: message"·"no such column: data" 처럼 스키마가 바뀐 경우(#115).
            snapshot.ErrorMessage = ReportFormatProblem("sqlite: " + ex.Message);
        }
        catch (Exception ex)
        {
            snapshot.ErrorMessage = ex.Message;
        }

        return snapshot;
    }

    /// <summary>
    /// 읽은 행으로 본 형식 변화(#115) — 기간 집계가 "오늘 사용 없음" 으로 조용히 비지 않게. 행이 적으면 판단하지 않는다
    /// (토큰 없이 끝난 요청 한두 개는 정상일 수 있다). 문제없으면 null.
    /// </summary>
    internal static string? DescribeFormatProblem(int scannedRows, int rowsWithTokens, int unreadableRows)
    {
        const int minRows = 3;
        if (scannedRows < minRows) return null;
        if (unreadableRows == scannedRows) return $"{scannedRows} assistant rows are not JSON objects";
        if (rowsWithTokens == 0) return $"{scannedRows} assistant rows have no 'tokens'";
        return null;
    }

    /// <summary>
    /// 기간 안에서 assistant 행을 하나도 못 찾았을 때 — 정말 안 쓴 것인지, <c>$.role</c>·<c>$.time.created</c> 자리가 바뀌어
    /// 조건에 안 걸린 것인지 가른다. 가장 최근 행 하나만 본다. 행이 없거나 모양이 같으면 null.
    /// </summary>
    internal static string? DescribeLatestMessageShape(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT data FROM message ORDER BY rowid DESC LIMIT 1";
        if (cmd.ExecuteScalar() is not string latest) return null;
        try
        {
            using var doc = JsonDocument.Parse(latest);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return "latest message is not a JSON object";
            var hasRole = root.TryGetProperty("role", out var role) && role.ValueKind == JsonValueKind.String;
            var hasCreated = root.TryGetProperty("time", out var time) && time.ValueKind == JsonValueKind.Object
                && time.TryGetProperty("created", out var created) && created.ValueKind == JsonValueKind.Number;
            if (hasRole && hasCreated) return null;
            var keys = string.Join(",", root.EnumerateObject().Select(p => p.Name).Take(20));
            return $"latest message lacks {(hasRole ? "" : "$.role ")}{(hasCreated ? "" : "$.time.created ")}(keys: {keys})";
        }
        catch (JsonException)
        {
            return "latest message is not JSON";
        }
    }

    /// <summary>진단 로그에 한 번 남기고(키·필드 이름만, 메시지 내용은 넣지 않는다) 화면 문구를 돌려준다.</summary>
    private static string ReportFormatProblem(string problem)
    {
        DiagnosticLog.Once("opencode-db-format:" + problem, $"OpenCode DB: 형식 변화 의심 — {problem} (#115).");
        return Loc.OpenCodeDbFormatChanged;
    }

    private static void AddPeriod(OpenCodePeriodUsage period, bool include, long tokens, decimal cost)
    {
        if (!include) return;
        period.Tokens += tokens;
        period.Requests++;
        period.CostUsd += cost;
    }

    /// <summary>retry-after 로 받아들이는 최대값(1년). 한도는 길어야 월 단위로 풀리니, 이보다 크면 형식이 바뀐 값이다.</summary>
    private const double MaxRetryAfterSeconds = 366 * 24 * 60 * 60;

    private static void DetectLimit(JsonElement root, long createdMs, ref long latestLimitMs, OpenCodeUsageDetails details)
    {
        if (!root.TryGetProperty("error", out var error)
            || error.ValueKind != JsonValueKind.Object
            || createdMs < latestLimitMs) return;
        var raw = error.GetRawText();
        string? kind = raw.Contains("GoUsageLimitError", StringComparison.Ordinal) ? "go"
            : raw.Contains("FreeUsageLimitError", StringComparison.Ordinal) ? "free"
            : null;
        if (kind == null) return;

        latestLimitMs = createdMs;
        details.LimitKind = kind;
        if (error.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("responseHeaders", out var headers)
            && headers.ValueKind == JsonValueKind.Object
            && headers.TryGetProperty("retry-after", out var retry)
            && retry.ValueKind == JsonValueKind.String
            && double.TryParse(retry.GetString(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var seconds)
            // 터무니없는 값은 버린다 — AddSeconds 가 범위를 넘으면 던져 이 행의 토큰까지 잃는다(#86).
            && seconds is >= 0 and <= MaxRetryAfterSeconds)
        {
            details.RetryAt = DateTimeOffset.FromUnixTimeMilliseconds(createdMs).AddSeconds(seconds);
        }
    }
}
