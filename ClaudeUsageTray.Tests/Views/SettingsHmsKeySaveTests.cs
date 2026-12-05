using System.IO;
using System.Windows;
using WButton = System.Windows.Controls.Button;
using WCheckBox = System.Windows.Controls.CheckBox;
using WPasswordBox = System.Windows.Controls.PasswordBox;
using WButtonBase = System.Windows.Controls.Primitives.ButtonBase;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.WeatherWarnings;
using ClaudeUsageTray.Tests.ViewModels;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>
/// DeepSeek(100milionseek) 키는 [저장]·Enter 로만 저장한다(#311). 리뷰 지적(#312): 키를 입력만 해 둔 채
/// 다른 설정을 바꾸면 그 공용 저장 경로가 입력 중인 키까지 저장·조회했다.
/// </summary>
[Collection("WpfTests")]
public class SettingsHmsKeySaveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cut-settings-hms-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task PendingKey_IsSavedOnlyByTheSaveButton()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            SettingsWindow? settings = null;
            try
            {
                settings = new SettingsWindow(vm) { Left = -10000, Top = -10000, ShowActivated = false };
                settings.Show();
                var keyBox = (WPasswordBox)settings.FindName("PwdHmsKey");
                var save = (WButton)settings.FindName("BtnHmsKeySave");
                var hideInactive = (WCheckBox)settings.FindName("ChkHideInactive");

                Assert.False(save.IsEnabled);
                keyBox.Password = "hms_pending_key";
                Assert.True(save.IsEnabled);

                // 다른 설정을 바꿔도 입력 중인 키는 저장되지 않고 칸에 남는다.
                hideInactive.IsChecked = hideInactive.IsChecked != true;
                hideInactive.RaiseEvent(new RoutedEventArgs(WButtonBase.ClickEvent));
                Assert.Equal("", vm.HmsApiKeyProtected);
                Assert.Equal("hms_pending_key", keyBox.Password);

                save.RaiseEvent(new RoutedEventArgs(WButtonBase.ClickEvent));
                Assert.Equal("hms_pending_key", ClaudeUsageTray.Services.Mobile.MobileSecret.Unprotect(vm.HmsApiKeyProtected));
                Assert.Equal("", keyBox.Password);
                Assert.False(save.IsEnabled);
            }
            finally
            {
                settings?.Close();
                settings?.Dispose();
                vm.Dispose();
            }
        });
    }

    // #316: DeepSeek 키 칸이 들어가며 트레이 탭 내용이 창 상한을 넘겨, 스크롤이 없던 그 탭의 아래쪽 설정이 잘렸다.
    // 탭 내용은 항목이 늘어도 잘리지 않게 모두 ScrollViewer 안에 둔다(docs/UI_GUIDELINES.md 5).
    [Theory]
    [InlineData("TabGeneral")]
    [InlineData("TabTray")]
    [InlineData("TabAlerts")]
    [InlineData("TabConnect")]
    [InlineData("TabWeather")]
    public async Task EveryTab_ScrollsInsteadOfClipping(string tabName)
    {
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            SettingsWindow? settings = null;
            try
            {
                settings = new SettingsWindow(vm);
                var tab = Assert.IsType<System.Windows.Controls.TabItem>(settings.FindName(tabName));
                var card = Assert.IsType<System.Windows.Controls.Border>(tab.Content);
                var scroll = Assert.IsType<System.Windows.Controls.ScrollViewer>(card.Child);
                // 탭 본문 높이는 창 MaxHeight 한 곳에서 정한다(#97) — 탭마다 고정 상한을 두면 창 상한·작은 화면과 어긋난다.
                Assert.True(double.IsPositiveInfinity(scroll.MaxHeight), $"{tabName} 의 ScrollViewer 에 MaxHeight 가 있다");
            }
            finally
            {
                settings?.Close();
                settings?.Dispose();
                vm.Dispose();
            }
        });
    }

    // #97: 작업 영역이 창 상한보다 낮으면 창을 줄인다(모든 탭이 스크롤되므로 내용은 잘리지 않는다).
    [Theory]
    [InlineData(1040, 720)]  // 1080p 100% — 디자인 상한 그대로
    [InlineData(472, 456)]   // 1366×768 150%(작업 영역 ≈ 472 DIP) — 작업 영역에 맞춤
    [InlineData(100, 200)]   // 못 읽은 값 — 하한
    public void WindowHeight_FitsTheWorkArea(double workAreaHeight, double expected) =>
        Assert.Equal(expected, SettingsWindow.FitHeight(SettingsWindow.DesignMaxHeight, workAreaHeight, 16));

    // #97: 슬라이더를 끄는 동안 눈금마다 설정 파일 전체를 다시 쓰지 않는다 — 조용해지거나 창이 숨을 때 한 번 저장한다.
    [Fact]
    public async Task SliderDrag_IsSavedOnceAfterItSettles()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            var settingsPath = Path.Combine(_dir, "claude-usage-tray.json");
            SettingsWindow? settings = null;
            try
            {
                settings = new SettingsWindow(vm);
                var slider = (System.Windows.Controls.Slider)settings.FindName("SliderPolling");
                var stamp = File.Exists(settingsPath) ? File.GetLastWriteTimeUtc(settingsPath) : DateTime.MinValue;

                slider.Value = 3;
                slider.Value = 4;
                slider.Value = 5;

                Assert.Equal(5, vm.PollingIntervalMinutes); // 화면·타이머 반영은 바로
                Assert.Equal(stamp, File.Exists(settingsPath) ? File.GetLastWriteTimeUtc(settingsPath) : DateTime.MinValue);

                settings.FlushPendingSliderSave();
                Assert.Equal(5, new SettingsService(settingsPath).Load().PollingIntervalMinutes);
            }
            finally
            {
                settings?.Close();
                settings?.Dispose();
                vm.Dispose();
            }
        });
    }

    // #89: 화면의 [저장]은 설정을 새 객체로 다시 만든다 — 더 새 버전이 쓴 모르는 키도 옮겨 담아야 한다.
    [Fact]
    public async Task SaveSettings_KeepsKeysWrittenByANewerVersion()
    {
        Directory.CreateDirectory(_dir);
        var settingsPath = Path.Combine(_dir, "claude-usage-tray.json");
        File.WriteAllText(settingsPath, """{ "PollingIntervalMinutes": 3, "FromTheFuture": "keep-me" }""");

        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                vm.PollingIntervalMinutes = 7;
                vm.SaveSettings();
            }
            finally
            {
                vm.Dispose();
            }
        });

        var json = File.ReadAllText(settingsPath);
        Assert.Contains("\"FromTheFuture\": \"keep-me\"", json);
        Assert.Equal(7, new SettingsService(settingsPath).Load().PollingIntervalMinutes);
    }

    // #274: 설정 저장 → 보낼 PC 이름. 이름 설정을 주입하므로 전역 PcName 을 건드리지 않아 병렬 테스트와 겹치지 않는다.
    [Fact]
    public async Task SavingThePcName_ChangesTheNameSentFromNowOn()
    {
        var pcName = new PcNameSetting();
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel(pcName);
            try
            {
                vm.PcAlias = "  거실\n  데스크톱-274  ";
                vm.SaveSettings();
                Assert.Equal("거실 데스크톱-274", pcName.Current);
                Assert.NotEqual("거실 데스크톱-274", PcName.Alias); // 앱 전체 이름은 그대로

                vm.PcAlias = "   ";
                vm.SaveSettings();
                Assert.Equal(Environment.MachineName, pcName.Current); // 비우면 컴퓨터 이름
            }
            finally
            {
                vm.Dispose();
            }
        });

        Assert.Equal("", new SettingsService(Path.Combine(_dir, "claude-usage-tray.json")).Load().PcAlias ?? "");
    }

    private MainViewModel CreateViewModel(PcNameSetting? pcName = null)
    {
        Directory.CreateDirectory(_dir);
        var settingsService = new SettingsService(Path.Combine(_dir, "claude-usage-tray.json"));
        var credService = new CredentialService(Path.Combine(_dir, ".credentials.json"));
        var notifier = new NotificationService(() => null);
        var weather = new WeatherService();
        var weatherAlert = new WeatherAlertService(
            weather, notifier, () => new NotificationSettings(), Array.Empty<IWeatherWarningProvider>());
        return new MainViewModel(new UsageApiService(credService), credService, new SessionMonitor(),
            new CodexUsageMonitor(), new OpenCodeUsageMonitor(), new AntigravityUsageMonitor(), notifier,
            settingsService, new UpdateService(), new HistoryService(_dir),
            new UsageSyncService(Path.Combine(_dir, "appdata")), weather, weatherAlert,
            claudeAccount: new ClaudeAccountProfileReader(Path.Combine(_dir, ".claude.json")), pcName: pcName);
    }
}
