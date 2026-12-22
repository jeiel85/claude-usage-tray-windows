using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public class UsageSyncService
{
    public const int DefaultApiSnapshotTtlMinutes = 5;
    public const int DefaultLocalSnapshotTtlHours = 24;

    private const string DeviceIdFileName = "usage-sync-device-id.txt";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string _appDataDirectory;
    private readonly Func<DateTimeOffset> _now;
    private readonly Func<string> _deviceName;
    private readonly object _deviceIdLock = new();
    private string? _deviceId;

    public UsageSyncService()
        : this(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeUsageTray"),
            () => DateTimeOffset.Now)
    {
        // 설정의 PC 이름(#271)을 스냅샷을 만들 때마다 읽는다 — 이름을 바꾸면 다음 스냅샷부터 다른 PC 에 보인다.
        _deviceName = () => PcName.Current;
    }

    public UsageSyncService(string appDataDirectory, Func<DateTimeOffset>? now = null, string? deviceName = null)
    {
        _appDataDirectory = appDataDirectory;
        _now = now ?? (() => DateTimeOffset.Now);
        var fixedName = string.IsNullOrWhiteSpace(deviceName) ? "unknown-device" : deviceName.Trim();
        _deviceName = () => fixedName;
    }

    public string DeviceId => EnsureDeviceId();

    /// <summary>이 PC 전용 앱 데이터 폴더(기기 ID 등). 테스트는 임시 폴더를 준다 — 같은 폴더에 두는 캐시도 따라간다(#99).</summary>
    internal string AppDataDirectory => _appDataDirectory;

    public bool IsConfigured(NotificationSettings settings) =>
        settings.UsageSyncEnabled && !string.IsNullOrWhiteSpace(settings.UsageSyncFolderPath);

    public UsageSyncSnapshot CreateSnapshot(
        string provider,
        string? accountKey,
        UsageSyncQuotaSnapshot? quota,
        UsageSyncLocalTotals localTotals,
        string? errorKind = null)
    {
        var now = _now();
        var normalizedProvider = NormalizeProvider(provider);
        if (quota is { ObservedAtUtc: null })
            quota.ObservedAtUtc = now.ToUniversalTime();

        return new UsageSyncSnapshot
        {
            SchemaVersion = UsageSyncSchema.CurrentVersion,
            AccountHash = BuildAccountHash(normalizedProvider, accountKey),
            Provider = normalizedProvider,
            DeviceId = DeviceId,
            DeviceName = _deviceName(),
            LocalDate = DateOnly.FromDateTime(now.LocalDateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ObservedAtUtc = now.ToUniversalTime(),
            Quota = quota,
            LocalTotals = NormalizeTotals(localTotals),
            ErrorKind = errorKind ?? "",
            Source = "local",
        };
    }

    public string WriteSnapshot(string syncRoot, UsageSyncSnapshot snapshot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(syncRoot);
        ArgumentNullException.ThrowIfNull(snapshot);

        var directory = GetSnapshotDirectory(syncRoot, snapshot.AccountHash, snapshot.Provider, snapshot.LocalDate);
        Directory.CreateDirectory(directory);

        var destinationPath = Path.Combine(directory, $"{SanitizePathPart(snapshot.DeviceId)}.json");
        var now = _now();
        var fingerprint = UnchangedFingerprint(snapshot);
        if (fingerprint != null && File.Exists(destinationPath))
        {
            lock (_lastWrites)
            {
                if (_lastWrites.TryGetValue(destinationPath, out var last) &&
                    last.Fingerprint == fingerprint && now - last.WrittenAt < UnchangedRewriteInterval && now >= last.WrittenAt)
                    return destinationPath;
            }
        }
        PreservePreviousQuotaIfNeeded(destinationPath, snapshot);
        var tempPath = Path.Combine(directory, $"{SanitizePathPart(snapshot.DeviceId)}.{Guid.NewGuid():N}.tmp");

        using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite))
        {
            JsonSerializer.Serialize(stream, snapshot, JsonOptions);
        }

        File.Move(tempPath, destinationPath, overwrite: true);
        lock (_lastWrites)
        {
            if (fingerprint != null) _lastWrites[destinationPath] = (fingerprint, now);
            else _lastWrites.Remove(destinationPath);
        }
        PruneOncePerDay(syncRoot, snapshot);
        return destinationPath;
    }

    /// <summary>
    /// 할당량 없이 내용이 같은 스냅샷을 다시 쓰는 간격(#113). 새로고침(기본 2분)마다 provider 5종을 모두 쓰면 하루 수천 번
    /// 클라우드 동기화 폴더로 업로드가 나가는데, 대부분은 이 PC 가 쓰지 않는 provider 의 빈 스냅샷이다.
    /// 읽는 쪽이 보는 신선도는 둘이다: 할당량은 <c>Quota.ObservedAtUtc</c>(API 신선도, 최소 1분)라 할당량이 든 스냅샷은 늘 쓰고,
    /// 토큰 합산은 스냅샷 <c>ObservedAtUtc</c> 를 로컬 신선도(최소 1시간, <see cref="DefaultLocalSnapshotTtlHours"/>)로 보므로
    /// 그보다 짧은 간격으로 하트비트처럼 다시 쓴다 — 그래야 변화 없는 PC 의 토큰이 합산에서 빠지지 않는다.
    /// </summary>
    public static readonly TimeSpan UnchangedRewriteInterval = TimeSpan.FromMinutes(30);

    private readonly Dictionary<string, (string Fingerprint, DateTimeOffset WrittenAt)> _lastWrites = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 건너뛸 수 있는 스냅샷의 내용 지문 — 할당량이 없는 것만(있으면 새 관측이라 늘 쓴다). 쓸 때마다 바뀌는 관측 시각은 뺀다.
    /// 할당량이 없으면 쓰기 전에 파일의 직전 할당량을 이어 붙이므로(<see cref="PreservePreviousQuotaIfNeeded"/>), 건너뛰어도
    /// 파일에 남는 할당량은 같다.
    /// </summary>
    private static string? UnchangedFingerprint(UsageSyncSnapshot snapshot) =>
        snapshot.Quota is not null
            ? null
            : JsonSerializer.Serialize(new
            {
                snapshot.SchemaVersion, snapshot.AccountHash, snapshot.Provider, snapshot.DeviceId, snapshot.DeviceName,
                snapshot.LocalDate, snapshot.LocalTotals, snapshot.ErrorKind, snapshot.Source, snapshot.AccountAlias,
                snapshot.AccountIdHash,
            }, JsonOptions);

    /// <summary>
    /// 이보다 오래된 날짜 폴더는 지운다(#113). 읽는 쪽은 오늘·어제 폴더만 보므로(<see cref="SelectQuotaCandidates"/>,
    /// PC 시간대가 달라도 하루 차이) 넉넉히 둔다 — 지우지 않으면 provider × 기기 × 날짜만큼 폴더가 끝없이 쌓여
    /// OneDrive 같은 동기화 클라이언트가 계속 훑는다.
    /// </summary>
    public const int SnapshotRetentionDays = 14;

    private readonly HashSet<string> _prunedFor = new(StringComparer.OrdinalIgnoreCase);

    private void PruneOncePerDay(string syncRoot, UsageSyncSnapshot snapshot)
    {
        if (!DateOnly.TryParseExact(snapshot.LocalDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var today))
            return;
        var key = string.Join('|', syncRoot, snapshot.AccountHash, snapshot.Provider, snapshot.LocalDate);
        lock (_prunedFor)
        {
            if (!_prunedFor.Add(key)) return;
        }
        PruneExpiredSnapshots(syncRoot, snapshot.AccountHash, snapshot.Provider, today);
    }

    /// <summary>
    /// Input : 공유 폴더, 계정 해시·provider, 오늘 날짜
    /// Output: 지운 스냅샷 파일 수
    /// 핵심 로직: 그 계정·provider 아래에서 이름이 날짜(yyyy-MM-dd)이고 보존 기간(<see cref="SnapshotRetentionDays"/>)보다
    ///           오래된 폴더의 스냅샷 파일(*.json, 쓰다 남은 *.tmp)을 지우고 비면 폴더도 지운다. 다른 PC 가 쓴 것도
    ///           지운다 — 아무도 읽지 않는 옛 날짜라서다(꺼 둔 PC 의 폴더도 남지 않게). 날짜가 아닌 폴더·그 밖의 파일은
    ///           건드리지 않는다. 여러 PC 가 동시에 지워도 되도록 파일·폴더 하나의 실패(이미 지워짐·잠김·권한)는 건너뛴다 —
    ///           다음 날 다시 시도한다.
    /// </summary>
    internal static int PruneExpiredSnapshots(string syncRoot, string accountHash, string provider, DateOnly today)
    {
        var providerDirectory = Path.Combine(syncRoot, SanitizePathPart(accountHash), SanitizePathPart(provider));
        var cutoff = today.AddDays(-SnapshotRetentionDays);
        var deleted = 0;

        IEnumerable<string> dateDirectories;
        try
        {
            if (!Directory.Exists(providerDirectory)) return 0;
            dateDirectories = Directory.GetDirectories(providerDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }

        foreach (var directory in dateDirectories)
        {
            if (!DateOnly.TryParseExact(Path.GetFileName(directory), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                date >= cutoff)
                continue;

            try
            {
                foreach (var file in Directory.EnumerateFiles(directory)
                             .Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                             .ToList())
                {
                    try
                    {
                        File.Delete(file);
                        deleted++;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GC.KeepAlive(ex); }
                }

                if (!Directory.EnumerateFileSystemEntries(directory).Any())
                    Directory.Delete(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GC.KeepAlive(ex); }
        }

        return deleted;
    }

    public UsageSyncReadResult ReadSnapshots(string syncRoot, string provider, string? accountKey, DateOnly localDate)
    {
        if (string.IsNullOrWhiteSpace(syncRoot))
            return new UsageSyncReadResult();

        var normalizedProvider = NormalizeProvider(provider);
        var accountHash = BuildAccountHash(normalizedProvider, accountKey);
        var dateText = localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var directory = GetSnapshotDirectory(syncRoot, accountHash, normalizedProvider, dateText);

        if (!Directory.Exists(directory))
            return new UsageSyncReadResult();

        var snapshots = new List<UsageSyncSnapshot>();
        var diagnostics = new List<UsageSyncReadDiagnostic>();

        foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var snapshot = JsonSerializer.Deserialize<UsageSyncSnapshot>(stream, JsonOptions);
                if (!IsValidSnapshot(snapshot, accountHash, normalizedProvider, dateText))
                {
                    diagnostics.Add(new UsageSyncReadDiagnostic(path, "invalid-contract"));
                    continue;
                }

                snapshot!.LocalTotals = NormalizeTotals(snapshot.LocalTotals);
                if (snapshot.Quota is { } quota)
                {
                    quota.Models ??= [];
                    quota.AdditionalQuotas = NormalizeAdditionalQuotas(quota.AdditionalQuotas);
                }
                snapshots.Add(snapshot);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                diagnostics.Add(new UsageSyncReadDiagnostic(path, ex.GetType().Name));
            }
        }

        return new UsageSyncReadResult
        {
            Snapshots = snapshots,
            Diagnostics = diagnostics,
        };
    }

    public UsageSyncSnapshot? SelectNewestQuotaSnapshot(IEnumerable<UsageSyncSnapshot> snapshots, TimeSpan ttl)
    {
        var nowUtc = _now().ToUniversalTime();
        return snapshots
            .Where(snapshot => snapshot.Quota is { HasData: true })
            .Where(snapshot => IsFresh(snapshot.Quota!.ObservedAtUtc ?? snapshot.ObservedAtUtc, ttl, nowUtc))
            .OrderByDescending(snapshot => snapshot.Quota!.ObservedAtUtc ?? snapshot.ObservedAtUtc)
            .FirstOrDefault();
    }

    /// <summary>
    /// 할당량 후보를 한 번에 고른다 — 신선도 기준(<paramref name="freshTtl"/>) 안의 최신 값과,
    /// 신선도를 무시한 최근 <see cref="LastResortMaxAge"/> 안의 최신 관측, 그리고 그 관측 중 창이
    /// 아직 유효해 최후 폴백으로 써도 되는 것. 모든 provider 가 이 한 곳에서 같은 규칙으로 고르므로,
    /// 호출부가 신선도용·최후폴백용 조회를 따로 짝지을 필요가 없다(한쪽만 베껴 쓰면 두 PC 가 동시에
    /// 조회 실패·백오프에 걸렸을 때 공백이 생기는 버그가 재발한다 — #156·#159).
    ///
    /// 공유 폴더는 날짜별로 나뉘어 있어 자정 직후에는 오늘 폴더에 할당량이 아직 없다. 그때만 어제
    /// 폴더를 추가로 읽어, "24시간 이내" 관측을 날짜 경계에서 놓치지 않게 한다. 오늘 자정 이후에
    /// 관측된 할당량이 하나라도 있으면 그것이 어제 것보다 항상 새롭기 때문에 어제 폴더는 읽지 않는다.
    ///
    /// 전제: 신선도(<c>ObservedAtUtc</c>) 판정은 다른 기기가 기록한 시각을 이 기기의 시계와 그대로
    /// 비교한다. 기기 간 시계가 크게 어긋나면 판정이 틀릴 수 있다(미래 시각은 5분까지만 허용).
    /// 최후 폴백의 창 유효성은 서버가 내려준 리셋 시각으로 판정하므로 이 전제에 덜 의존한다.
    /// </summary>
    public UsageSyncQuotaCandidates SelectQuotaCandidates(
        string syncRoot,
        string provider,
        string? accountKey,
        DateOnly today,
        IReadOnlyList<UsageSyncSnapshot> todaySnapshots,
        TimeSpan freshTtl,
        string? accountIdHash = null)
    {
        // 오늘 폴더에 있다고 오늘 관측은 아니다 — OpenCode 처럼 캐시된 값의 원래 관측 시각을 보존해
        // 쓰는 경우 00:05 에 쓴 스냅샷이 어제 23:20 관측을 담을 수 있다. 오늘 자정 이후 관측이
        // 있어야만 어제 폴더(모두 자정 전 관측)보다 새롭다고 확정할 수 있다.
        // 단, 시간대가 이 PC 보다 늦은 PC 는 지금도 "어제" 폴더에 쓴다(#158) — 그 폴더에 오늘 자정 뒤에 쓰인 파일이
        // 있으면 오늘 관측이 있어도 읽는다(파일 수정 시각만 보므로 내용을 내려받지 않는다).
        var todayStart = new DateTimeOffset(DateTime.SpecifyKind(today.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local));
        var pool = new List<UsageSyncSnapshot>(todaySnapshots);
        if (!string.IsNullOrWhiteSpace(syncRoot))
        {
            var hasTodayObservation = todaySnapshots.Any(snapshot =>
                snapshot.Quota is { HasData: true } quota &&
                (quota.ObservedAtUtc ?? snapshot.ObservedAtUtc) >= todayStart);
            if (!hasTodayObservation || HasFilesWrittenSince(syncRoot, provider, accountKey, today.AddDays(-1), todayStart))
                pool.AddRange(ReadSnapshots(syncRoot, provider, accountKey, today.AddDays(-1)).Snapshots);
            // 시간대가 이 PC 보다 앞선 PC 는 이 PC 의 "내일" 폴더에 쓴다(#158). 할당량은 계정 단위라 그 값도 지금 값이다.
            // 그런 PC 가 없으면 폴더가 없어 바로 끝난다.
            pool.AddRange(ReadSnapshots(syncRoot, provider, accountKey, today.AddDays(1)).Snapshots);
        }
        // 다른 계정에 로그인한 PC 의 값은 뺀다(#113·#363). 계정을 모르는 쪽(이 PC 또는 그 스냅샷)이 있으면 가를 수 없어 둔다.
        pool.RemoveAll(snapshot => !IsSameAccountOrUnknown(snapshot, accountIdHash));

        // 신선한 값도 창 검사를 거친다 — 몇 분 전 관측이라도 그 사이 리셋을 지났다면(13:58 관측,
        // 14:00 리셋, 14:01 조회) 리셋 전 %를 그대로 보여주게 된다.
        var now = _now();
        var fresh = SelectNewestQuotaSnapshot(pool, freshTtl);
        if (!IsQuotaWindowStillActive(fresh, now))
            fresh = null;
        var lastObserved = SelectNewestQuotaSnapshot(pool, LastResortMaxAge);
        var lastResort = IsQuotaWindowStillActive(lastObserved, now) ? lastObserved : null;
        return new UsageSyncQuotaCandidates(fresh, lastObserved, lastResort);
    }

    /// <summary>
    /// 그 날짜 폴더에 <paramref name="since"/> 이후 수정된 스냅샷 파일이 있는가 — 시간대가 늦은 PC 가 아직 그 날짜로 쓰고 있는지 본다.
    /// 목록·수정 시각만 읽는다. 폴더가 없거나 읽을 수 없으면 false(지금까지처럼 그 폴더를 건너뛴다).
    /// </summary>
    private static bool HasFilesWrittenSince(string syncRoot, string provider, string? accountKey, DateOnly date, DateTimeOffset since)
    {
        var normalizedProvider = NormalizeProvider(provider);
        var directory = GetSnapshotDirectory(syncRoot, BuildAccountHash(normalizedProvider, accountKey), normalizedProvider,
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        try
        {
            if (!Directory.Exists(directory)) return false;
            var sinceUtc = since.UtcDateTime;
            return Directory.EnumerateFiles(directory, "*.json").Any(path => File.GetLastWriteTimeUtc(path) >= sinceUtc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GC.KeepAlive(ex);
            return false;
        }
    }

    /// <summary>
    /// 로그인 계정 식별자의 해시(#113·#363) — 공유 폴더를 계정 없이 묶는 provider(Codex·Antigravity)가 스냅샷에 싣는다.
    /// 식별자를 모르면 null. 원문은 싣지 않는다.
    /// </summary>
    public static string? BuildAccountIdHash(string provider, string? accountId) =>
        string.IsNullOrWhiteSpace(accountId) ? null : BuildAccountHash(provider, "id:" + accountId.Trim());

    /// <summary>
    /// 같은 계정의 값인가 — 이 PC 의 계정(<paramref name="accountIdHash"/>)과 스냅샷의 계정이 둘 다 알려져 있고 다를 때만 거짓.
    /// 로그인하지 않은 PC(이 기능이 필요한 바로 그 PC)·이 필드가 없던 버전의 스냅샷은 지금까지처럼 같은 계정으로 본다.
    /// </summary>
    internal static bool IsSameAccountOrUnknown(UsageSyncSnapshot snapshot, string? accountIdHash) =>
        string.IsNullOrEmpty(accountIdHash) ||
        string.IsNullOrEmpty(snapshot.AccountIdHash) ||
        string.Equals(snapshot.AccountIdHash, accountIdHash, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 최후 폴백 후보로 볼 관측의 최대 나이. 신선도 기준(최대 60분)을 넘긴 값이라도 이 안이면
    /// 창이 아직 유효한지 따져 볼 가치가 있다 — 사용량 %는 창이 끝날 때까지 증가만 하므로
    /// 오래된 값도 "적어도 이만큼은 썼다"는 유효한 하한이다.
    /// </summary>
    public static readonly TimeSpan LastResortMaxAge = TimeSpan.FromDays(1);

    /// <summary>
    /// 스냅샷이 담은 할당량 창이 지금도 유효한지 — 하나라도 리셋이 지난 창이 있다면 그 %는
    /// 실제로는 0%대로 돌아갔을 값이라, 오래된 스냅샷을 최후 폴백으로 쓰면 부풀려 보인다.
    /// provider 마다 창을 담는 모양이 달라 각각 확인한다.
    /// <list type="bullet">
    /// <item>Claude·Codex: <c>ShortResetAt</c>/<c>LongResetAt</c> 중 있는 것만 검사한다(Codex 주간
    /// 전용 플랜은 Short 가 비어 있다). 둘 다 모르는 구버전 스냅샷은 판단 근거가 없어 허용한다.</item>
    /// <item>OpenCode: 롤링·주간·월간 세 창이 서로 독립적으로 리셋되므로 하나라도 지났으면 거부한다.</item>
    /// <item>Antigravity: 모델별 리셋만 있다. 화면(ApplyQuota)이 리셋을 모르거나 지난 모델을 걸러내므로,
    /// 아직 보여줄 모델이 하나도 없으면 거부한다.</item>
    /// </list>
    /// </summary>
    public static bool IsQuotaWindowStillActive(UsageSyncSnapshot? candidate, DateTimeOffset now)
    {
        if (candidate?.Quota is not { HasData: true } quota)
            return false;
        if (UsageCalculator.IsWindowEnded(quota.ShortResetAt, now) || UsageCalculator.IsWindowEnded(quota.LongResetAt, now))
            return false;
        if (quota.OpenCode is { } openCode &&
            (UsageCalculator.IsWindowEnded(openCode.Rolling.ResetAt, now) ||
             UsageCalculator.IsWindowEnded(openCode.Weekly.ResetAt, now) ||
             UsageCalculator.IsWindowEnded(openCode.Monthly.ResetAt, now)))
            return false;
        if (quota.Models is { Length: > 0 } models &&
            !models.Any(model =>
                (model.ResetAt is { } resetAt && resetAt > now) ||
                AntigravityUsageMonitor.IsUntouchedBucketWithoutReset(model.ModelId, model.Window, model.RemainingFraction, model.ResetAt)))
            return false;
        return true;
    }

    public UsageSyncMergedLocalTotals MergeLocalTotals(IEnumerable<UsageSyncSnapshot> snapshots, TimeSpan ttl)
    {
        var nowUtc = _now().ToUniversalTime();
        var latestPerDevice = snapshots
            .Where(snapshot => IsFresh(snapshot, ttl, nowUtc))
            .Where(snapshot => snapshot.LocalTotals.HasData)
            .GroupBy(snapshot => snapshot.DeviceId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderByDescending(snapshot => snapshot.ObservedAtUtc).First())
            .ToList();

        var merged = new UsageSyncMergedLocalTotals
        {
            DeviceCount = latestPerDevice.Count,
            LatestObservedAtUtc = latestPerDevice.Count == 0
                ? null
                : latestPerDevice.Max(snapshot => snapshot.ObservedAtUtc),
            HourlyTokens = new long[24],
        };

        foreach (var snapshot in latestPerDevice)
        {
            var totals = snapshot.LocalTotals;
            merged.InputTokens += totals.InputTokens;
            merged.OutputTokens += totals.OutputTokens;
            merged.CacheReadTokens += totals.CacheReadTokens;
            merged.CacheWriteTokens += totals.CacheWriteTokens;
            merged.SessionCount += totals.SessionCount;
            merged.RequestCount += totals.RequestCount;

            for (var i = 0; i < merged.HourlyTokens.Length && i < totals.HourlyTokens.Length; i++)
            {
                merged.HourlyTokens[i] += totals.HourlyTokens[i];
            }
        }

        return merged;
    }

    public static string BuildAccountHash(string provider, string? accountKey)
    {
        var material = $"{NormalizeProvider(provider)}:{(string.IsNullOrWhiteSpace(accountKey) ? "default" : accountKey.Trim())}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(material));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string GetSnapshotDirectory(string syncRoot, string accountHash, string provider, string localDate) =>
        Path.Combine(syncRoot, SanitizePathPart(accountHash), SanitizePathPart(provider), SanitizePathPart(localDate));

    /// <summary>
    /// 공유 폴더 파일은 외부 입력이다 — 목록·요소·문자열이 null 로 적혀 있어도(손으로 고친 파일 등)
    /// 받는 쪽이 null 을 만나지 않게 고친다. 화면 갱신 도중 예외가 나면 그 뒤 상태 갱신이 통째로 멈춘다.
    /// </summary>
    private static UsageSyncAdditionalQuota[] NormalizeAdditionalQuotas(UsageSyncAdditionalQuota?[]? quotas)
    {
        if (quotas is null) return [];

        var normalized = new List<UsageSyncAdditionalQuota>(quotas.Length);
        foreach (var quota in quotas)
        {
            if (quota is null) continue;
            quota.LimitId ??= "";
            quota.LimitName ??= "";
            normalized.Add(quota);
        }
        return [.. normalized];
    }

    private static bool IsValidSnapshot(UsageSyncSnapshot? snapshot, string accountHash, string provider, string dateText) =>
        snapshot is not null &&
        snapshot.SchemaVersion == UsageSyncSchema.CurrentVersion &&
        string.Equals(snapshot.AccountHash, accountHash, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(snapshot.Provider, provider, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(snapshot.LocalDate, dateText, StringComparison.Ordinal) &&
        !string.IsNullOrWhiteSpace(snapshot.DeviceId);

    private static bool IsFresh(UsageSyncSnapshot snapshot, TimeSpan ttl, DateTimeOffset nowUtc)
    {
        return IsFresh(snapshot.ObservedAtUtc, ttl, nowUtc);
    }

    private static bool IsFresh(DateTimeOffset observedAt, TimeSpan ttl, DateTimeOffset nowUtc)
    {
        var observed = observedAt.ToUniversalTime();
        return observed >= nowUtc - ttl && observed <= nowUtc.AddMinutes(5);
    }

    private static void PreservePreviousQuotaIfNeeded(string destinationPath, UsageSyncSnapshot snapshot)
    {
        if (snapshot.Quota is { HasData: true } || !File.Exists(destinationPath))
            return;

        try
        {
            using var stream = new FileStream(destinationPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var previous = JsonSerializer.Deserialize<UsageSyncSnapshot>(stream, JsonOptions);
            if (previous?.Quota is { HasData: true } previousQuota &&
                string.Equals(previous.AccountHash, snapshot.AccountHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(previous.Provider, snapshot.Provider, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(previous.LocalDate, snapshot.LocalDate, StringComparison.Ordinal) &&
                string.Equals(previous.DeviceId, snapshot.DeviceId, StringComparison.OrdinalIgnoreCase) &&
                // 같은 날 다른 계정으로 바꾼 PC 가 새 계정 이름으로 옛 계정의 할당량·크레딧을 내보내지 않게(PR #368 리뷰).
                string.Equals(previous.AccountIdHash, snapshot.AccountIdHash, StringComparison.OrdinalIgnoreCase))
            {
                snapshot.Quota = previousQuota.WithCreditsFrom(snapshot.Quota);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            GC.KeepAlive(ex);
        }
    }

    private static UsageSyncLocalTotals NormalizeTotals(UsageSyncLocalTotals? totals)
    {
        totals ??= new UsageSyncLocalTotals();
        var hourly = new long[24];
        if (totals.HourlyTokens is not null)
        {
            for (var i = 0; i < hourly.Length && i < totals.HourlyTokens.Length; i++)
            {
                hourly[i] = totals.HourlyTokens[i];
            }
        }

        totals.HourlyTokens = hourly;
        return totals;
    }

    private string EnsureDeviceId()
    {
        lock (_deviceIdLock)
        {
            if (!string.IsNullOrWhiteSpace(_deviceId))
                return _deviceId;

            Directory.CreateDirectory(_appDataDirectory);
            var path = Path.Combine(_appDataDirectory, DeviceIdFileName);
            if (File.Exists(path))
            {
                using var readStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(readStream, Encoding.UTF8);
                var existing = reader.ReadToEnd().Trim();
                if (IsValidDeviceId(existing))
                {
                    _deviceId = existing;
                    return _deviceId;
                }
            }

            _deviceId = Guid.NewGuid().ToString("N");
            using var writeStream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            using var writer = new StreamWriter(writeStream, Encoding.UTF8);
            writer.Write(_deviceId);
            return _deviceId;
        }
    }

    private static bool IsValidDeviceId(string value) =>
        value.Length == 32 && value.All(static c => Uri.IsHexDigit(c));

    private static string NormalizeProvider(string provider) =>
        SanitizePathPart(string.IsNullOrWhiteSpace(provider) ? UsageProviderKind.Claude : provider.Trim().ToLowerInvariant());

    internal static string SanitizePathPart(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            builder.Append(char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_');
        }

        var sanitized = builder.ToString();
        if (sanitized.Length == 0)
            return "_";
        // "."·".." 가 든 값은 경로 탐색을 막으려 점을 바꾸되, 원래 값의 짧은 해시를 붙여 서로 다른 값이 한 이름으로
        // 겹치지 않게 한다(#344) — 예전에는 모두 "_" 로 접혀 그런 ID 를 가진 기기끼리 스냅샷을 덮어썼다.
        // 정상 ID(32자리 hex 기기 ID·계정 해시·provider·날짜)에는 점이 둘 이어지지 않으므로 파일 이름이 그대로다.
        if (sanitized == "." || sanitized.Contains("..", StringComparison.Ordinal))
            return sanitized.Replace('.', '_') + "-" + ShortHash(value);
        return sanitized;
    }

    private static string ShortHash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)), 0, 6).ToLowerInvariant();
}
