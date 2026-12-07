using System.IO;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// 재시작 직후 API 가 막혀 있어도 마지막으로 성공한 Claude 할당량을 보인다(#99). 읽는 규칙은 동기화의 최후 폴백과 같다.
/// </summary>
public class LastClaudeQuotaCacheTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cut-last-quota-" + Guid.NewGuid().ToString("N"));
    private readonly DateTimeOffset _now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private string CachePath => Path.Combine(_dir, LastClaudeQuotaCache.FileName);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private UsageSyncQuotaSnapshot Quota(double shortPct = 0.42, double longPct = 0.17, int shortResetHours = 2) => new()
    {
        HasData = true,
        ShortUsagePercent = shortPct,
        LongUsagePercent = longPct,
        ShortResetAt = _now.AddHours(shortResetHours),
        LongResetAt = _now.AddDays(3),
    };

    [Fact]
    public void SavedQuota_IsReadBackForTheSameAccount_AfterARestart()
    {
        new LastClaudeQuotaCache(CachePath).Save("org-a", Quota(), _now);

        var loaded = new LastClaudeQuotaCache(CachePath).TryLoad("org-a", _now.AddMinutes(30)); // 새 인스턴스 = 재시작

        Assert.NotNull(loaded);
        Assert.Equal(0.42, loaded!.Quota!.ShortUsagePercent);
        Assert.Equal(0.17, loaded.Quota.LongUsagePercent);
        Assert.Equal(_now.AddHours(2), loaded.Quota.ShortResetAt);
        Assert.Equal(_now, loaded.ObservedAtUtc);
    }

    [Fact]
    public void OtherAccount_GetsNothing()
    {
        new LastClaudeQuotaCache(CachePath).Save("org-a", Quota(), _now);
        Assert.Null(new LastClaudeQuotaCache(CachePath).TryLoad("org-b", _now));
        Assert.Null(new LastClaudeQuotaCache(CachePath).TryLoad(null, _now));
    }

    // 리셋이 지난 창의 % 는 실제로는 0% 대로 돌아간 값이라 보이지 않는다(동기화 최후 폴백과 같은 규칙).
    [Fact]
    public void WindowThatAlreadyReset_IsNotShown()
    {
        new LastClaudeQuotaCache(CachePath).Save("org-a", Quota(shortResetHours: 1), _now);
        Assert.Null(new LastClaudeQuotaCache(CachePath).TryLoad("org-a", _now.AddHours(1).AddMinutes(1)));
    }

    [Fact]
    public void ObservationOlderThanTheLastResortAge_IsNotShown()
    {
        var quota = Quota(shortResetHours: 48);
        new LastClaudeQuotaCache(CachePath).Save("org-a", quota, _now);
        Assert.Null(new LastClaudeQuotaCache(CachePath).TryLoad("org-a", _now + UsageSyncService.LastResortMaxAge + TimeSpan.FromMinutes(1)));
    }

    // 값이 그대로면 2분마다 같은 내용을 다시 쓰지 않는다.
    [Fact]
    public void UnchangedQuota_IsNotRewritten()
    {
        var cache = new LastClaudeQuotaCache(CachePath);
        cache.Save("org-a", Quota(), _now);
        File.SetLastWriteTimeUtc(CachePath, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        cache.Save("org-a", Quota(), _now.AddMinutes(2));
        Assert.Equal(2000, File.GetLastWriteTimeUtc(CachePath).Year);

        cache.Save("org-a", Quota(shortPct: 0.5), _now.AddMinutes(4));
        Assert.NotEqual(2000, File.GetLastWriteTimeUtc(CachePath).Year);
    }

    // 기본 한도가 둘 다 100% 로 멈춘 뒤에도 추가 사용 금액은 계속 바뀐다 — 그 변화도 저장해야 재시작 뒤 옛 금액이 돌아오지 않는다(PR #368 리뷰).
    [Fact]
    public void ExtraUsageChange_IsSavedEvenWhenBaseLimitsStayTheSame()
    {
        UsageSyncQuotaSnapshot Full(double used)
        {
            var q = Quota(shortPct: 1.0, longPct: 1.0);
            q.ExtraUsage = new UsageSyncExtraUsage { IsEnabled = true, UsedCredits = used, MonthlyLimit = 5000, Currency = "USD", DecimalPlaces = 2 };
            return q;
        }

        var cache = new LastClaudeQuotaCache(CachePath);
        cache.Save("org-a", Full(1200), _now);
        cache.Save("org-a", Full(1850), _now.AddMinutes(2));

        var loaded = new LastClaudeQuotaCache(CachePath).TryLoad("org-a", _now.AddMinutes(3));
        Assert.Equal(1850, loaded!.Quota!.ExtraUsage!.UsedCredits);
    }

    // 같은 할당량이 하루 넘게 이어져도(리셋이 먼 주간 한도) 계속 확인된 값이면 재시작 뒤 버려지지 않는다 —
    // 내용이 같다고 쓰지 않으면 처음 관측 시각이 LastResortMaxAge 를 넘겼다(PR #368 리뷰).
    [Fact]
    public void UnchangedQuota_KeepsItsObservationTimeFresh()
    {
        var cache = new LastClaudeQuotaCache(CachePath);
        var quota = Quota(shortResetHours: 48);
        var last = _now;
        for (var t = _now; t <= _now.AddHours(26); t = t.AddMinutes(2))
        {
            cache.Save("org-a", quota, t);
            last = t;
        }

        var loaded = new LastClaudeQuotaCache(CachePath).TryLoad("org-a", last.AddMinutes(1));

        Assert.NotNull(loaded);
        Assert.True(last - loaded!.ObservedAtUtc < LastClaudeQuotaCache.ObservedAtRefreshInterval);
    }

    // 403 첫 감지 시각의 하한(#372) — 창이 지났거나 LastResortMaxAge 를 넘겨 게이지에 쓰지 않는 값이어도 성공 시각은 읽는다.
    [Fact]
    public void LastObservedAt_IsReadEvenWhenTheQuotaIsNoLongerUsable()
    {
        new LastClaudeQuotaCache(CachePath).Save("org-a", Quota(shortResetHours: 1), _now);

        var cache = new LastClaudeQuotaCache(CachePath);
        Assert.Null(cache.TryLoad("org-a", _now.AddDays(3)));
        Assert.Equal(_now, cache.TryGetLastObservedAtUtc("org-a"));
        Assert.Null(cache.TryGetLastObservedAtUtc("org-b"));
    }

    [Fact]
    public void BrokenFile_IsIgnored()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(CachePath, "{ not json");
        Assert.Null(new LastClaudeQuotaCache(CachePath).TryLoad("org-a", _now));
    }
}
