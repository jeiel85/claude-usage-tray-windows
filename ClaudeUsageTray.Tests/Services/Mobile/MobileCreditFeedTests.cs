using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.Mobile;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.Services.Mobile;

/// <summary>
/// 휴대폰 피드의 크레딧(#365). PC 팝업에만 있던 Console 크레딧·Codex 크레딧 잔액을 휴대폰 할당량에 싣는다.
/// Claude 공유 폴더·PC 동기화 스냅샷에는 Console 크레딧을 싣지 않는다(Codex 크레딧은 #353 부터 동기화 — UsageSyncHardeningTests).
/// </summary>
public class MobileCreditFeedTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 3, 0, 0, TimeSpan.Zero);

    private static UsageSyncQuotaSnapshot Quota() => new() { HasData = true, ShortUsagePercent = 0.3 };

    [Fact]
    public void ConsoleCreditsAreCopiedIntoThePhoneQuota()
    {
        var credits = new ClaudeConsoleCredits(5780, 10000, 2, "USD", Now.AddDays(20), Now.AddDays(-10));

        var quota = MainViewModel.WithMobileCredits(Quota(), credits, null);

        Assert.NotNull(quota!.ConsoleCredits);
        Assert.Equal(5780, quota.ConsoleCredits!.RemainingMinor);
        Assert.Equal(10000, quota.ConsoleCredits.GrantedMinor);
        Assert.Equal(2, quota.ConsoleCredits.Exponent);
        Assert.Equal("USD", quota.ConsoleCredits.Currency);
        Assert.Equal(Now.AddDays(20), quota.ConsoleCredits.ExpiresAt);
        Assert.Equal(Now.AddDays(-10), quota.ConsoleCredits.GrantedAt);
        Assert.Null(quota.CodexCredits);
    }

    [Fact]
    public void CodexCreditsAreCopiedIntoThePhoneQuota()
    {
        var quota = MainViewModel.WithMobileCredits(Quota(), null, new CodexCredits(12.5m, false));

        Assert.Equal(12.5m, quota!.CodexCredits!.Balance);
        Assert.False(quota.CodexCredits.Unlimited);
        Assert.Null(quota.ConsoleCredits);
    }

    // #367 로 바뀐 동작: 예전에는 할당량이 없으면(조회 실패·Codex 리셋 시각 없음) 크레딧도 빠진 채 null 이었다
    // (옛 테스트 MissingQuotaStaysMissing_SoTheFeedKeepsThePreviousOne). 이제는 크레딧만 담은 쿼터(HasData=false)를 보내고,
    // "피드가 직전 쿼터를 잇는다" 는 동작은 그대로 지키면서 그 위에 새 크레딧을 얹는다(아래 두 번째 테스트).
    [Fact]
    public void MissingQuotaStillCarriesCredits()
    {
        var quota = MainViewModel.WithMobileCredits(null, new ClaudeConsoleCredits(1, 2, 2, "USD", null), null);

        Assert.NotNull(quota);
        Assert.False(quota!.HasData);
        Assert.Equal(1, quota.ConsoleCredits!.RemainingMinor);
        Assert.Null(MainViewModel.WithMobileCredits(null, null, null));
    }

    // 크레딧 시각은 크레딧을 실제로 읽은 시각이다 — 캐시·일시 실패로 이어 보이는 옛 값에 갱신 시각을 찍지 않는다(PR #371 리뷰).
    [Fact]
    public void CreditsCarryTheTimeTheyWereRead()
    {
        var readAt = Now.AddMinutes(-40);
        var quota = MainViewModel.WithMobileCredits(Quota(), null, new CodexCredits(1m, false) { ReadAtUtc = readAt })!;
        Assert.Equal(readAt, quota.CreditsObservedAtUtc);

        var console = MainViewModel.WithMobileCredits(Quota(), new ClaudeConsoleCredits(1, 2, 2, "USD", null) { ReadAtUtc = readAt }, null)!;
        Assert.Equal(readAt, console.CreditsObservedAtUtc);

        Assert.Null(MainViewModel.WithMobileCredits(Quota(), null, null)!.CreditsObservedAtUtc);
        Assert.Null(MainViewModel.WithMobileCredits(Quota(), null, new CodexCredits(1m, false))!.CreditsObservedAtUtc); // 모르면 비움
    }

    // 할당량 조회가 실패해 크레딧만 새로 읽힌 경우, 이어 붙인 쿼터의 크레딧 시각은 직전 할당량 시각이 아니라 새로 읽은 시각이다(Backlog, PR #368 리뷰).
    [Fact]
    public void KeptQuota_TakesTheNewCreditsReadTime()
    {
        var feed = new MobileUsageFeed();
        var quotaAt = DateTimeOffset.UtcNow.AddMinutes(-30);
        var previous = MainViewModel.WithMobileCredits(Quota(), new ClaudeConsoleCredits(5000, 10000, 2, "USD", null) { ReadAtUtc = quotaAt }, null)!;
        previous.ObservedAtUtc = quotaAt;
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", quotaAt, "", previous, null));

        var readAt = DateTimeOffset.UtcNow;
        var creditsOnly = MainViewModel.WithMobileCredits(null, new ClaudeConsoleCredits(4000, 10000, 2, "USD", null) { ReadAtUtc = readAt }, null);
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", readAt, "rate_limited", creditsOnly, null));

        var sent = feed.Current("pc-a").Single().Quota!;
        Assert.Equal(quotaAt, sent.ObservedAtUtc);
        Assert.Equal(readAt, sent.CreditsObservedAtUtc);
        Assert.Equal(quotaAt, previous.CreditsObservedAtUtc);
    }

    // #375: Claude API 가 막힌 동안 휴대폰·다른 PC 에 가는 값. 휴대폰에는 직전 값이 원래 관측·리셋 시각 그대로 가서, 리셋이 지나면
    // 휴대폰이 스스로 0% 로 내린다(AccountAggregatorTest). 다른 PC 는 리셋이 지난 값을 고르지 않는다.
    [Fact]
    public void BlockedApi_KeepsTheEndedWindowsOwnResetTime()
    {
        var feed = new MobileUsageFeed();
        var observedAt = DateTimeOffset.UtcNow.AddMinutes(-50);
        var resetAt = observedAt.AddMinutes(20); // 막혀 있는 사이에 끝난 창
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", observedAt, "",
            new UsageSyncQuotaSnapshot { HasData = true, ShortUsagePercent = 0.9, ShortResetAt = resetAt, ShortWindowMinutes = 300 }, null));
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", DateTimeOffset.UtcNow, "rate_limited", null, null));

        var sent = feed.Current("pc-a").Single().Quota!;
        Assert.Equal(observedAt, sent.ObservedAtUtc);
        Assert.Equal(resetAt, sent.ShortResetAt);
        Assert.False(UsageSyncService.IsQuotaWindowStillActive(new UsageSyncSnapshot { Quota = sent }, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void FeedKeepsThePreviousQuotaButShowsTheNewCredits()
    {
        var feed = new MobileUsageFeed();
        var previous = MainViewModel.WithMobileCredits(Quota(), new ClaudeConsoleCredits(5000, 10000, 2, "USD", null), null)!;
        previous.ObservedAtUtc = DateTimeOffset.UtcNow;
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", DateTimeOffset.UtcNow, "", previous, null));

        // 다음 갱신: 사용량 조회는 실패, Console 크레딧은 새로 읽음.
        var creditsOnly = MainViewModel.WithMobileCredits(null, new ClaudeConsoleCredits(4000, 10000, 2, "USD", null), null);
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", DateTimeOffset.UtcNow, "rate_limited", creditsOnly, null));

        var sent = feed.Current("pc-a").Single().Quota!;
        Assert.True(sent.HasData);
        Assert.Equal(0.3, sent.ShortUsagePercent);
        Assert.Equal(4000, sent.ConsoleCredits!.RemainingMinor);
        // 이미 보낸 직전 쿼터 객체는 고치지 않는다.
        Assert.Equal(5000, previous.ConsoleCredits!.RemainingMinor);

        // 새 크레딧이 없으면 직전 쿼터의 크레딧 그대로.
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", DateTimeOffset.UtcNow, "rate_limited", null, null));
        Assert.Equal(4000, feed.Current("pc-a").Single().Quota!.ConsoleCredits!.RemainingMinor);
    }

    [Fact]
    public void SyncSnapshotsCarryNoCredits()
    {
        var usage = new UsageResponse { FiveHour = new UsageWindow { Utilization = 30 } };

        var quota = MainViewModel.CreateClaudeQuotaSnapshot(usage, []);

        Assert.NotNull(quota);
        Assert.Null(quota!.ConsoleCredits);
        Assert.Null(quota.CodexCredits);
    }
}
