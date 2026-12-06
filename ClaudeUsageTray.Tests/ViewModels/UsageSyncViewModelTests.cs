using System.IO;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.WeatherWarnings;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.ViewModels;

/// <summary>
/// 동기화를 화면에 반영하는 MainViewModel 경로.
/// #113: 공유 폴더 동기화 실패가 상태 문구로 남고, 설정 창을 열 때(RefreshUsageSyncStatus) "준비됨" 으로 덮이지 않는다.
/// #353: 다른 PC 에서 받은 추가 사용 줄을 이 PC 언어로 만들고, 언어를 바꾸면 바로 다시 만든다.
/// </summary>
[Collection("WpfTests")]
[Trait("Category", "Integration")]
public sealed class UsageSyncViewModelTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cut-syncstatus-" + Guid.NewGuid().ToString("N"));

    public UsageSyncViewModelTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    [Fact]
    public async Task SyncFailure_StaysVisibleAfterTheSettingsWindowRefreshesTheStatus()
    {
        // 공유 폴더 자리에 파일이 있으면 폴더를 만들 수 없어 쓰기가 실패한다(오프라인·권한 없는 폴더와 같은 결과).
        var blocked = Path.Combine(_dir, "not-a-folder");
        File.WriteAllText(blocked, "x");

        await WpfTestHost.RunAsync(async () =>
        {
            var vm = CreateViewModel();
            try
            {
                vm.UsageSyncEnabled = true;
                vm.UsageSyncFolderPath = blocked;

                await vm.RefreshAsync();
                var failedPrefix = Loc.UsageSyncFailed("");
                Assert.StartsWith(failedPrefix, vm.UsageSyncStatusLabel, StringComparison.Ordinal);

                vm.RefreshUsageSyncStatus();
                Assert.StartsWith(failedPrefix, vm.UsageSyncStatusLabel, StringComparison.Ordinal);

                // 폴더를 바꾸면 옛 실패는 지운다.
                vm.UsageSyncFolderPath = Path.Combine(_dir, "sync");
                Assert.DoesNotContain(failedPrefix, vm.UsageSyncStatusLabel, StringComparison.Ordinal);
            }
            finally
            {
                vm.Dispose();
            }
        });
    }

    [Fact]
    public async Task SyncedExtraUsage_FollowsThisPcsLanguage()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var original = Loc.CurrentLang;
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage("en");
                var extra = new ExtraUsage
                {
                    IsEnabled = false, CreditsEverEnabled = true, MonthlyLimit = 2300, UsedCredits = 0,
                    Currency = "USD", DecimalPlaces = 2, DisabledReason = "out_of_credits",
                };
                var quota = MainViewModel.CreateClaudeQuotaSnapshot(
                    new UsageResponse { FiveHour = new UsageWindow { Utilization = 30 }, ExtraUsage = extra }, [])!;
                // 보낸 PC 는 한국어였다 — 완성 문구는 한국어, 원재료는 같이 실림.
                quota.ExtraCreditsLabel = "$0.00 / $23.00 · 크레딧 없음";
                Assert.NotNull(quota.ExtraUsage);

                vm.ApplySyncedClaudeQuota(new UsageSyncSnapshot { DeviceId = "other", DeviceName = "Other", Quota = quota });
                Assert.Equal("$0.00 / $23.00 · " + Loc.ExtraUsageOutOfCredits, vm.ClaudeVm.ExtraCreditsLabel);

                Loc.SetLanguage("ko"); // LanguageChanged → MainViewModel.OnLanguageChanged 가 문구를 다시 만든다
                Assert.Equal("$0.00 / $23.00 · " + Loc.ExtraUsageOutOfCredits, vm.ClaudeVm.ExtraCreditsLabel);

                // 원재료가 없는 옛 PC 스냅샷은 보낸 문구 그대로.
                quota.ExtraUsage = null;
                quota.ExtraCreditsLabel = "old label";
                vm.ApplySyncedClaudeQuota(new UsageSyncSnapshot { DeviceId = "old", DeviceName = "Old", Quota = quota });
                Assert.Equal("old label", vm.ClaudeVm.ExtraCreditsLabel);
            }
            finally
            {
                Loc.SetLanguage(original);
                vm.Dispose();
            }
            return Task.CompletedTask;
        });
    }

    private MainViewModel CreateViewModel()
    {
        if (System.Windows.Application.Current == null)
            new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };

        var settingsService = new SettingsService(Path.Combine(_dir, "claude-usage-tray.json"));
        var credService = new CredentialService(Path.Combine(_dir, ".credentials.json"));
        var notifier = new NotificationService(() => null);
        var weather = new WeatherService();
        return new MainViewModel(new UsageApiService(credService), credService, new SessionMonitor(), new CodexUsageMonitor(),
            new OpenCodeUsageMonitor(), new AntigravityUsageMonitor(), notifier, settingsService, new UpdateService(),
            new HistoryService(_dir), new UsageSyncService(Path.Combine(_dir, "appdata")), weather,
            new WeatherAlertService(weather, notifier, () => new NotificationSettings(), Array.Empty<IWeatherWarningProvider>()),
            claudeAccount: new ClaudeAccountProfileReader(Path.Combine(_dir, ".claude.json")));
    }
}
