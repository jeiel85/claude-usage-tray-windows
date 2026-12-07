using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 이 PC 가 마지막으로 성공한 Claude 할당량을 디스크에 남긴다(#99). 앱을 다시 켠 직후 API 가 막혀 있으면(429 쿨다운·토큰 갱신 실패)
/// 메모리의 마지막 값이 사라져 게이지가 "—" 로만 보였다. 동기화(공유 폴더·PC 동기화)를 켠 PC 는 자기 스냅샷이 최후 폴백
/// (<see cref="UsageSyncService.SelectQuotaCandidates"/>)으로 이미 이 역할을 하지만, 동기화를 쓰지 않는 PC 에는 없었다.
/// 읽는 규칙은 그 최후 폴백과 같다: 같은 계정, 관측 뒤 <see cref="UsageSyncService.LastResortMaxAge"/> 안, 창이 아직 유효
/// (<see cref="UsageSyncService.IsQuotaWindowStillActive"/>) — 리셋이 지난 창의 % 를 보여 주지 않는다.
/// 계정은 해시로만 남긴다(동기화 스냅샷과 같은 <see cref="UsageSyncService.BuildAccountHash"/>).
/// </summary>
public sealed class LastClaudeQuotaCache
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _path;
    private string? _lastWrittenKey;
    private DateTimeOffset _lastWrittenObservedAt;

    /// <summary>
    /// 내용이 같아도 이만큼 지나면 관측 시각을 새로 써 둔다. 같은 할당량이 하루 넘게 이어지면(리셋 없는 주간 한도 등)
    /// 처음 쓴 관측 시각이 <see cref="UsageSyncService.LastResortMaxAge"/> 를 넘겨, 방금 API 로 확인한 값을 다시 켠 뒤
    /// 버리게 된다(PR #368 리뷰).
    /// </summary>
    public static readonly TimeSpan ObservedAtRefreshInterval = TimeSpan.FromMinutes(30);

    public const string FileName = "last-claude-quota.json";

    /// <param name="path">캐시 파일 경로. 앱은 동기화 서비스와 같은 앱 데이터 폴더(<c>%AppData%\ClaudeUsageTray</c>)에 둔다.</param>
    public LastClaudeQuotaCache(string path) => _path = path;

    /// <summary>
    /// 성공한 할당량을 남긴다. 할당량 전체(추가 사용 금액·모델별 한도 포함)가 지난번에 쓴 것과 같으면 쓰지 않는다 — 2분마다 같은
    /// 내용을 다시 쓰지 않게. 기본 % 와 리셋 시각만 비교하면, 둘 다 100% 로 멈춘 뒤 바뀌는 추가 사용 금액이 저장되지 않는다(PR #368 리뷰).
    /// 같은 내용이어도 <see cref="ObservedAtRefreshInterval"/> 이 지나면 관측 시각을 갱신하려고 다시 쓴다.
    /// </summary>
    public void Save(string? accountKey, UsageSyncQuotaSnapshot quota, DateTimeOffset observedAtUtc)
    {
        if (!quota.HasData) return;
        var accountHash = UsageSyncService.BuildAccountHash(UsageProviderKind.Claude, accountKey);
        var key = accountHash + "|" + JsonSerializer.Serialize(quota, JsonOptions);
        if (key == _lastWrittenKey && observedAtUtc - _lastWrittenObservedAt < ObservedAtRefreshInterval) return;

        var snapshot = new UsageSyncSnapshot
        {
            Provider = UsageProviderKind.Claude,
            AccountHash = accountHash,
            ObservedAtUtc = observedAtUtc,
            Quota = quota,
            Source = "local-cache",
        };
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(snapshot, JsonOptions));
            File.Move(temp, _path, overwrite: true);
            _lastWrittenKey = key;
            _lastWrittenObservedAt = observedAtUtc;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 캐시를 못 남겨도 지금 화면은 그대로다 — 다음 성공 때 다시 시도한다.
            System.Diagnostics.Trace.TraceWarning($"[LastClaudeQuotaCache] save failed: {ex.Message}");
        }
    }

    /// <summary>같은 계정의 아직 유효한 마지막 값. 없거나 오래됐거나 창이 지났으면 null.</summary>
    public UsageSyncSnapshot? TryLoad(string? accountKey, DateTimeOffset now)
    {
        var snapshot = ReadForAccount(accountKey);
        if (snapshot is null) return null;
        if (now - snapshot.ObservedAtUtc > UsageSyncService.LastResortMaxAge) return null;
        return UsageSyncService.IsQuotaWindowStillActive(snapshot, now) ? snapshot : null;
    }

    /// <summary>
    /// 같은 계정이 마지막으로 조회에 성공한 시각(나이·창과 무관). 403 이 처음 보인 시각을 모를 때 그 하한으로 쓴다(#372).
    /// 같은 내용은 <see cref="ObservedAtRefreshInterval"/> 마다만 다시 쓰므로 실제 마지막 성공보다 그만큼 이를 수 있다.
    /// </summary>
    public DateTimeOffset? TryGetLastObservedAtUtc(string? accountKey) => ReadForAccount(accountKey)?.ObservedAtUtc;

    private UsageSyncSnapshot? ReadForAccount(string? accountKey)
    {
        UsageSyncSnapshot? snapshot;
        try
        {
            if (!File.Exists(_path)) return null;
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            snapshot = JsonSerializer.Deserialize<UsageSyncSnapshot>(stream, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Trace.TraceWarning($"[LastClaudeQuotaCache] read failed: {ex.Message}");
            return null;
        }

        if (snapshot is null) return null;
        return snapshot.AccountHash == UsageSyncService.BuildAccountHash(UsageProviderKind.Claude, accountKey) ? snapshot : null;
    }
}
