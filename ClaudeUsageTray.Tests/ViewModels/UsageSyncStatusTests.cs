using System.IO;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.WeatherWarnings;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.ViewModels;

/// <summary>
/// #113: 공유 폴더 동기화 실패가 상태 문구로 남고, 설정 창을 열 때(RefreshUsageSyncStatus) "준비됨" 으로 덮이지 않는다.
/// </summary>
[Collection("WpfTests")]
[Trait("Category", "Integration")]
public sealed class UsageSyncStatusTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cut-syncstatus-" + Guid.NewGuid().ToString("N"));

    public UsageSyncStatusTests() => Directory.CreateDirectory(_dir);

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
