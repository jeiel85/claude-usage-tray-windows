using System.Diagnostics;
using System.IO;
using System.Windows;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.WeatherWarnings;
using ClaudeUsageTray.Tests.ViewModels;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>
/// #361: 간단히 보기의 DeepSeek·Antigravity 시간선은 값을 낸 행(<c>LeadRow</c>)에 묶이는데, 행이 없을 때(null) 바인딩 진단이
/// 디버그 출력에 남아 진짜 바인딩 오류를 찾기 어려웠다. 팝업을 실제로 띄워 데이터 바인딩 추적에 LeadRow 경로 메시지가 없는지 본다.
/// </summary>
[Collection("WpfTests")]
[Trait("Category", "Integration")]
public sealed class PopupBindingTraceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cut-bindtrace-" + Guid.NewGuid().ToString("N"));

    public PopupBindingTraceTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    [Fact]
    public async Task CompactRows_WithoutLeadRow_LeaveNoBindingTrace()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var listener = new CollectingListener();
            var source = PresentationTraceSources.DataBindingSource;
            // 디버거가 붙지 않은 테스트 실행에서는 WPF 추적이 꺼져 있다 — Refresh 가 켠다(그 뒤에 수준을 정해야 덮이지 않는다).
            PresentationTraceSources.Refresh();
            var previousLevel = source.Switch.Level;
            source.Listeners.Add(listener);
            source.Switch.Level = SourceLevels.All;
            var vm = CreateViewModel();
            UsagePopup? popup = null;
            try
            {
                Assert.Null(vm.HmsVm.LeadRow);
                Assert.Null(vm.AntigravityVm.LeadRow);
                vm.KeepPopupAboveTaskbar = true;
                popup = new UsagePopup(vm) { ShowActivated = false, Left = -20000, Top = 0 };
                popup.Show();
                popup.UpdateLayout();

                // DataItem=null 줄(정보 10)은 DataContext 가 붙기 전 모든 바인딩이 한 번씩 남기는 것이라 대상이 아니다.
                // 고친 증상은 DataContext(MainViewModel)가 있는데 경로 중간(LeadRow)이 null 이라 남던 정보 41·20·21 줄이다.
                var markerMessages = listener.Messages
                    .Where(m => (m.Contains("LeadRow", StringComparison.Ordinal) || m.Contains("MarkerRow", StringComparison.Ordinal))
                                && !m.Contains("DataItem=null", StringComparison.Ordinal))
                    .ToList();
                Assert.True(markerMessages.Count == 0, string.Join(Environment.NewLine, markerMessages));
            }
            finally
            {
                popup?.Close();
                vm.Dispose();
                source.Listeners.Remove(listener);
                source.Switch.Level = previousLevel;
            }
        });
    }

    private sealed class CollectingListener : TraceListener
    {
        public List<string> Messages { get; } = [];
        private string _pending = "";

        public override void Write(string? message) => _pending += message;

        public override void WriteLine(string? message)
        {
            Messages.Add(_pending + message);
            _pending = "";
        }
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
