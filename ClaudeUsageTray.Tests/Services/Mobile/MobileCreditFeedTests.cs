using ClaudeUsageTray.Models;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.Services.Mobile;

/// <summary>
/// 휴대폰 피드의 크레딧(#365). PC 팝업에만 있던 Console 크레딧·Codex 크레딧 잔액을 휴대폰 할당량에 싣고,
/// 공유 폴더·PC 동기화 스냅샷에는 싣지 않는다.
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

    [Fact]
    public void MissingQuotaStaysMissing_SoTheFeedKeepsThePreviousOne() =>
        Assert.Null(MainViewModel.WithMobileCredits(null, new ClaudeConsoleCredits(1, 2, 2, "USD", null), null));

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
