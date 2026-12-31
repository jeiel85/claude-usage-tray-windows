using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using SQLitePCL;
using Application = System.Windows.Application;

namespace ClaudeUsageTray;

public partial class App : Application
{
    private static Mutex? _mutex;
    private NotifyIcon? _trayIcon;
    private MainViewModel? _vm;
    private UsagePopup? _popup;
    private OpenCodeWebUsageService? _openCodeWebUsage;
    private HmsUsageService? _hmsUsage;
    private ClaudeConsoleCreditService? _consoleCredits;

    private TrayMenu? _trayMenu;

    private readonly bool _startsTrayApp;

    public App() : this(startsTrayApp: true)
    {
    }

    /// <param name="startsTrayApp">
    /// false 면 App.xaml 리소스만 올리고 트레이 앱은 띄우지 않는다 (테스트용 주입점, #186).
    /// WPF 는 Application 생성자에서 Startup 을 디스패처에 올려 두므로, Run() 없이 디스패처만 돌려도
    /// OnStartup 이 실행돼 실제 설정·히스토리·OpenCode 웹 세션을 쓰는 앱이 통째로 뜬다.
    /// </param>
    internal App(bool startsTrayApp)
    {
        _startsTrayApp = startsTrayApp;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (!_startsTrayApp) return;

        // SQLite·WebView2 의 네이티브 DLL 을 본인 전용 폴더에서 불러온다 — 둘을 쓰는 어떤 코드보다 먼저.
        NativeLibraries.Load();
        // SQLitePCLRaw 네이티브 라이브러리 초기화 (OpenCode DB 접근 전 필수)
        SQLitePCL.Batteries.Init();

        _mutex = new Mutex(true, "ClaudeUsageTray_SingleInstance_v1", out bool isNewInstance);
        if (!isNewInstance)
        {
            System.Windows.MessageBox.Show(
                "Claude Usage Tray가 이미 실행 중입니다.\n트레이 아이콘을 확인해 주세요.",
                "Claude Usage Tray",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            ShowCrashDialog(args.Exception);
            args.Handled = true;
            Shutdown(1);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                ShowCrashDialog(ex);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ShowCrashDialog(args.Exception);
            args.SetObserved();
        };

        var settingsService = new SettingsService();
        var credService = new CredentialService();
        var apiService = new UsageApiService(credService);
        var sessionMonitor = new SessionMonitor();
        var codexMonitor = new CodexUsageMonitor();
        var openCodeMonitor = new OpenCodeUsageMonitor();
        _openCodeWebUsage = new OpenCodeWebUsageService();
        // 키는 설정 화면이 바꾸는 즉시 다음 조회에 반영되도록 ViewModel 의 현재 값을 그때그때 푼다(#306).
        _hmsUsage = new HmsUsageService(() => Services.Mobile.MobileSecret.Unprotect(_vm?.HmsApiKeyProtected));
        _consoleCredits = new ClaudeConsoleCreditService();
        var antigravityMonitor = new AntigravityUsageMonitor();
        var notifier = new NotificationService(() => _trayIcon);
        var updater = new UpdateService();
        _ = Task.Run(UpdateService.RestoreExecutableAccess);
        var history = new HistoryService();
        var usageSync = new UsageSyncService();

        var weather = new Services.WeatherService();
        var nwsProvider = new Services.WeatherWarnings.NwsWeatherWarningProvider();
        var jmaProvider = new Services.WeatherWarnings.JmaWeatherWarningProvider();
        var weatherAlert = new Services.WeatherAlertService(
            weather, notifier, () => _vm?.GetCurrentSettings() ?? new NotificationSettings(),
            [nwsProvider, jmaProvider]);

        _vm = new MainViewModel(apiService, credService, sessionMonitor, codexMonitor,
            openCodeMonitor, antigravityMonitor, notifier, settingsService, updater, history, usageSync, weather, weatherAlert,
            _openCodeWebUsage, hmsUsage: _hmsUsage, consoleCredits: _consoleCredits);
        // 휴대폰 앱 푸시(#222): 앱이 QR 로 연결되면 알림이 토픽 없이 휴대폰 앱으로 간다.
        notifier.AppPush = _vm.Mobile;
        notifier.SendsPhoneAlerts = () => _vm?.NtfySendFromThisPc ?? true;
        _popup = new UsagePopup(_vm);

        _trayIcon = new NotifyIcon
        {
            Text = Loc.AgentUsageTitle,
            Icon = TrayIconRenderer.CreateIcon(0),
            Visible = true
        };

        _trayIcon.MouseClick += OnTrayClick;

        _trayMenu = new TrayMenu(_vm, openSettings: () => _popup?.ShowSettingsWindow(), quit: Shutdown);
        _trayIcon.ContextMenuStrip = _trayMenu.Strip;

        // Subscribe to PropertyChanged for tray icon updates
        _vm.PropertyChanged += OnVmIconPropertyChanged;
        _vm.ClaudeVm.PropertyChanged += OnVmIconPropertyChanged;

        // 풍선 알림은 트레이 아이콘을 만든 UI 스레드에서 띄운다.
        _ = Task.Run(() => InstalledApp.AfterStart(settingsService,
            (title, body) => Dispatcher.BeginInvoke(() => notifier.ShowLocalNotice(title, body))));

        await _vm.StartAsync();
    }

    private void OnVmIconPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (!ShouldUpdateTrayIcon(sender, args.PropertyName))
            return;

        Dispatcher.Invoke(() =>
        {
            if (_vm is null || _trayIcon is null) return;

            // Tray gauge reflects the selected or auto-prioritized provider
            var oldIcon = _trayIcon.Icon;

            // Determine if the current active provider has an error
            bool currentHasError = _vm.EffectiveTrayProvider switch
            {
                UsageProviderKind.Claude => _vm.ClaudeVm.HasError,
                UsageProviderKind.Codex => _vm.CodexHasError,
                UsageProviderKind.OpenCode => _vm.OpenCodeHasError,
                // 할당량을 못 받은 상태(미로그인 포함)에서 0% 게이지를 그리면 여유가 100% 라는 뜻으로 읽힌다
                UsageProviderKind.Antigravity => !_vm.AntigravityHasData,
                _ => false
            };

            Icon? newIcon = null;
            try
            {
                newIcon = TrayIconRenderer.CreateIcon(currentHasError ? TrayIconRenderer.Unknown : _vm.TrayUsagePercent);
                _trayIcon.Icon = newIcon;
                oldIcon?.Dispose();
                newIcon = null;
            }
            catch (ExternalException ex)
            {
                newIcon?.Dispose();
                Debug.WriteLine($"[TrayIcon] draw error: {ex.Message}");
            }

            // Multi-provider summary in tooltip — respects HideInactiveProviders
            bool hide = _vm.HideInactiveProviders;
            bool openCodeEmpty = _vm.OpenCodeOutputLabel    is "—" or "" or null;

            var parts = new System.Collections.Generic.List<string>();
            string currentKind = _vm.EffectiveTrayProvider;

            if (!(hide && _vm.ClaudeVm.HasError))
            {
                string mark = currentKind == UsageProviderKind.Claude ? "*" : "";
                parts.Add($"{mark}Claude {(_vm.ClaudeVm.HasError ? "—" : $"{_vm.ClaudeVm.ShortPercent:P0}")}");
            }
            if (!(hide && _vm.CodexHasError))
            {
                string mark = currentKind == UsageProviderKind.Codex ? "*" : "";
                parts.Add($"{mark}Codex {(_vm.CodexHasError ? "—" : $"{_vm.CodexPercent:P0}")}");
            }
            if (!(hide && (_vm.OpenCodeHasError || openCodeEmpty)))
            {
                string mark = currentKind == UsageProviderKind.OpenCode ? "*" : "";
                parts.Add($"{mark}OC {(_vm.OpenCodeHasError ? "—" : (openCodeEmpty ? "-" : _vm.OpenCodeOutputLabel))}");
            }
            // 툴팁은 127자 제한이라 OpenCode(OC)처럼 줄여 쓴다. 표시를 끄면 HasData 도 거짓이 된다.
            if (_vm.AntigravityHasData || (!hide && _vm.IsAntigravityEnabled))
            {
                string mark = currentKind == UsageProviderKind.Antigravity ? "*" : "";
                parts.Add($"{mark}AG {(_vm.AntigravityHasData ? $"{_vm.AntigravityPercent:P0}" : "—")}");
            }

            string body = parts.Count == 0 ? "—" : string.Join(" · ", parts);
            string tooltip = $"{Loc.AgentUsageTitle}\n{body}";

            // Weather line (v1.29.0) — uses short location to keep within NotifyIcon 127-char budget
            if (_vm.WeatherShowInTrayTooltip && !string.IsNullOrEmpty(_vm.WeatherTooltipLabel))
            {
                tooltip += $"\n📍 {_vm.WeatherTooltipLabel}";
            }

            // NotifyIcon szTip supports 128 chars on Vista+; cap at 127 to leave room for null terminator.
            _trayIcon.Text = tooltip.Length > 127 ? tooltip[..127] : tooltip;
        });
    }

    private static bool ShouldUpdateTrayIcon(object? sender, string? propertyName) =>
        sender switch
        {
            MainViewModel => string.IsNullOrEmpty(propertyName) || propertyName is
                nameof(MainViewModel.TrayUsagePercent) or
                nameof(MainViewModel.TrayDisplayMode) or
                nameof(MainViewModel.EffectiveTrayProvider) or
                nameof(MainViewModel.CodexHasError) or
                nameof(MainViewModel.OpenCodeHasError) or
                nameof(MainViewModel.HasError) or
                nameof(MainViewModel.HideInactiveProviders) or
                nameof(MainViewModel.IsAntigravityEnabled) or
                nameof(MainViewModel.AntigravityHasData) or
                nameof(MainViewModel.AntigravityPercent) or
                nameof(MainViewModel.OpenCodeOutputLabel) or
                nameof(MainViewModel.LblAppTitle) or
                nameof(MainViewModel.WeatherTooltipLabel) or
                nameof(MainViewModel.WeatherShowInTrayTooltip) or
                nameof(MainViewModel.WeatherHasError),
            ClaudeViewModel => propertyName is
                nameof(ClaudeViewModel.ShortPercent) or
                nameof(ClaudeViewModel.HasError),
            _ => false
        };

    private void OnTrayClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        if (_popup == null) return;

        if (_popup.IsVisible)
        {
            _popup.Hide();
        }
        else
        {
            _popup.ShowNearTray();
        }
    }

    private static void ShowCrashDialog(Exception ex)
    {
        var msg = $"Claude Usage Tray에서 예기치 않은 오류가 발생했습니다.\n\n" +
                  $"{ex.GetType().Name}: {ex.Message}\n\n" +
                  $"GitHub Issues에 아래 내용을 첨부해 신고해 주세요:\n{ex}";
        System.Windows.MessageBox.Show(msg, "Claude Usage Tray — 오류",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Unsubscribe from PropertyChanged to prevent memory leaks
        if (_vm != null)
        {
            _vm.PropertyChanged -= OnVmIconPropertyChanged;
            _vm.ClaudeVm.PropertyChanged -= OnVmIconPropertyChanged;
        }

        _vm?.Dispose();
        _popup?.Dispose();
        _openCodeWebUsage?.Dispose();
        _hmsUsage?.Dispose();
        _consoleCredits?.Dispose();

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _trayMenu?.Dispose();
        // Mutex 는 획득한 스레드에서만 해제할 수 있다. 종료가 다른 스레드에서 시작되면
        // ReleaseMutex() 가 ApplicationException 을 던져 종료 경로 전체가 무너진다.
        // 해제하지 못해도 프로세스가 끝나면 OS 가 회수하므로 단일 인스턴스 보장에는 영향이 없다.
        try
        {
            _mutex?.ReleaseMutex();
        }
        catch (ApplicationException ex)
        {
            Debug.WriteLine($"[App] Mutex release skipped (not owning thread): {ex.Message}");
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }
}
