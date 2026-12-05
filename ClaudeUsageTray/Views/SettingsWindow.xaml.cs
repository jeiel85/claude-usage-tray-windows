using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.Forecasts;
using ClaudeUsageTray.Models;
using Windows.Devices.Geolocation;
using Forms = System.Windows.Forms;

namespace ClaudeUsageTray.Views;

public partial class SettingsWindow : Window, IDisposable
{
    private readonly MainViewModel _vm;
    private bool _disposed = false;
    private bool _isLoadingValues = false;
    /// <summary>
    /// WinForms 대화상자(동기화 폴더 찾아보기)가 떠 있는 동안 true. 그 대화상자는 <see cref="Window.OwnedWindows"/> 에 잡히지 않아,
    /// 설정 창이 비활성화되면 "바깥 클릭" 으로 보고 숨었고 팝업이 그 위로 다시 떠 대화상자를 가렸다(#333).
    /// </summary>
    private bool _nativeDialogOpen;

    /// <summary>
    /// 슬라이더는 끌 때 눈금마다 값이 바뀐다. 그때마다 설정 파일 전체를 다시 쓰고 휴대폰 연동을 다시 적용하지 않도록,
    /// 마지막 변경 뒤 잠깐 조용해지면 한 번만 저장한다(#97). 화면 반영(라벨·투명도·폴링 간격)은 바로 한다.
    /// </summary>
    private readonly System.Windows.Threading.DispatcherTimer _sliderSaveDebounce;
    internal static readonly TimeSpan SliderSaveDelay = TimeSpan.FromMilliseconds(400);

    public SettingsWindow(MainViewModel vm)
    {
        _vm = vm;
        _isLoadingValues = true;
        _sliderSaveDebounce = new System.Windows.Threading.DispatcherTimer { Interval = SliderSaveDelay };
        _sliderSaveDebounce.Tick += (_, _) => FlushPendingSliderSave();
        InitializeComponent();

        MouseLeftButtonDown += (_, e) => DragMove();
        // 자기 소유의 자식 창(QR 연결 창 등)으로 포커스가 넘어간 것은 "바깥 클릭"이 아니다. 여기서 숨으면
        // UsagePopup 이 IsVisibleChanged 로 팝업을 다시 Activate 해, Topmost 팝업이 그 자식 창을 덮는다 (#232).
        Deactivated += (_, _) => { if (OwnedWindows.Count == 0 && !_nativeDialogOpen) Hide(); };
        PreviewKeyDown += OnPreviewKeyDown;
        // 바깥을 눌러 창이 숨으면 칸의 LostFocus 가 오지 않는다(키보드 포커스만 떠난다) — 입력해 둔 별명을 여기서 저장한다(#307).
        IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is not false) return;
            CommitClaudeAccountAlias(this, new RoutedEventArgs());
            FlushPendingSliderSave(); // 끌다가 바로 바깥을 눌러 숨겨도 마지막 값이 남게
        };

        Loc.LanguageChanged += OnLanguageChanged;
        _vm.PropertyChanged += OnVmPropertyChanged;
        _vm.Mobile.Changed += OnMobileChanged;

        // v1.27.0: 컨텐츠 크기 변경(탭 전환/언어 변경/표시 옵션 추가 등) 시 우하단 앵커 자동 유지
        // — popup 과 동일하게 작업표시줄 침범 방지 (UsagePopup 의 OnSizeChangedKeepAnchor 와 같은 패턴)
        SizeChanged += OnSizeChangedKeepAnchor;

        ApplyLocalization();
        LoadValues();
    }

    /// <summary>
    /// 설정 창 사이즈가 변경되면(탭 전환으로 컨텐츠 높이 변경 등) 우하단 모서리 앵커를 다시 적용.
    /// </summary>
    private void OnSizeChangedKeepAnchor(object sender, SizeChangedEventArgs e)
    {
        if (!IsLoaded || !IsVisible) return;
        AnchorToTrayCorner();
    }

    /// <summary>
    /// 설정 창을 우하단(작업표시줄 위) 8px 마진 위치로 정렬. 화면 work area 밖으로 밀려나지 않도록 클램프.
    /// </summary>
    private void AnchorToTrayCorner()
    {
        var workArea = SystemParameters.WorkArea;
        // 작업 영역이 창 상한보다 낮으면(1366×768·150% 등) 창을 작업 영역에 맞춰 줄인다 — 모든 탭이 스크롤되므로
        // 내용은 잘리지 않고, 창 아래가 작업 표시줄 뒤로 밀려나지 않는다(#97·#253).
        MaxHeight = FitHeight(DesignMaxHeight, workArea.Height, 16);
        Left = workArea.Right - Width - 8;
        Top  = Math.Max(workArea.Top, workArea.Bottom - ActualHeight - 8);
    }

    /// <summary>XAML 의 창 상한(MaxHeight="720"). 작업 영역이 이보다 낮으면 <see cref="FitHeight"/> 로 줄인다.</summary>
    internal const double DesignMaxHeight = 720;

    /// <summary>
    /// Input : 디자인 상한, 작업 영역 높이(DIP), 위아래 여백 합
    /// Output: 창에 줄 상한 — 작업 영역에 들어가는 쪽. 너무 작은 값(작업 영역을 못 읽은 경우 등)은 200 으로 받친다.
    /// </summary>
    internal static double FitHeight(double designMax, double workAreaHeight, double margin) =>
        Math.Max(200, Math.Min(designMax, workAreaHeight - margin));

    private void OnVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.EffectiveTrayProvider))
        {
            Dispatcher.Invoke(UpdateTrayAutoHelp);
        }
        // 설정 창이 열린 채로 계정을 바꾸면(#307) 별명 칸·안내를 새 계정 것으로 바꾼다.
        else if (e.PropertyName is nameof(MainViewModel.ClaudeAccountAlias)
                 or nameof(MainViewModel.ClaudeAccountLabel)
                 or nameof(MainViewModel.CanEditClaudeAccountAlias))
        {
            Dispatcher.Invoke(() => UpdateClaudeAccountAliasField(force: false));
        }
        // 동기화 결과(실패 이유 포함, #113)는 갱신 중 백그라운드에서 바뀐다 — 창이 열려 있으면 바로 보인다.
        else if (e.PropertyName == nameof(MainViewModel.UsageSyncStatusLabel))
        {
            Dispatcher.BeginInvoke(() => LblUsageSyncStatus.Text = _vm.UsageSyncStatusLabel);
        }
    }

    /// <summary>
    /// 별명 칸의 값·활성 여부·안내 문구를 지금 계정에 맞춘다(#307). 입력 중이면(포커스가 칸에 있으면) 값은 덮어쓰지 않는다 —
    /// 저장 직후 돌아오는 변경 알림이 타이핑을 지우지 않게. force 는 창을 처음 채울 때.
    /// </summary>
    private void UpdateClaudeAccountAliasField(bool force)
    {
        TxtClaudeAccountAlias.IsEnabled = _vm.CanEditClaudeAccountAlias;
        if (force || !TxtClaudeAccountAlias.IsKeyboardFocusWithin)
            TxtClaudeAccountAlias.Text = _vm.ClaudeAccountAlias;
        UpdateClaudeAccountAliasHint();
    }

    private void UpdateClaudeAccountAliasHint() =>
        LblClaudeAccountAliasHint.Text = _vm.CanEditClaudeAccountAlias
            ? Loc.ClaudeAccountAliasHint(_vm.ClaudeAccountLabel)
            : Loc.ClaudeAccountAliasSignedOut;

    private void OnLanguageChanged()
    {
        Dispatcher.Invoke(() =>
        {
            ApplyLocalization();
            LangItemSystem.Content = Loc.LanguageSystem;
        });
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        bool isEsc   = e.Key == System.Windows.Input.Key.Escape;
        bool isCtrlW = e.Key == System.Windows.Input.Key.W && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0;
        bool isAltF4 = e.Key == System.Windows.Input.Key.F4 && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Alt) != 0;

        if (isEsc || isCtrlW || isAltF4)
        {
            Hide();
            e.Handled = true;
        }
    }

    private const string StartupRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupRegName = "ClaudeUsageTray";

    private static void SetStartup(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegKey, writable: true);
        if (key is null) return;
        if (enable)
        {
            var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
                          ?? System.AppContext.BaseDirectory + "ClaudeUsageTray.exe";
            key.SetValue(StartupRegName, $"\"{exe}\"");
        }
        else
        {
            key.DeleteValue(StartupRegName, throwOnMissingValue: false);
        }
    }

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegKey);
        return key?.GetValue(StartupRegName) is not null;
    }

    private void ApplyLocalization()
    {
        TitleText.Text                      = Loc.Settings;
        LblGeneral.Text                     = Loc.NotificationsEnabled;
        ChkEnabled.Content                  = Loc.NotificationsEnabled;
        ChkRateLimit.Content                = Loc.NotifyRateLimit;
        ChkQuotaReset.Content               = Loc.NotifyQuotaReset;
        ChkStartWithWindows.Content         = Loc.StartWithWindows;
        BtnTestNotification.Content         = Loc.TestNotification;
        LblTestNotificationHint.Text        = Loc.TestNotificationHint;
        LblThresholds.Text                  = Loc.ThresholdsLabel;
        LblNtfyTitle.Text                   = Loc.NtfyTitle;
        LblNtfyDesc.Text                   = Loc.NtfyDesc;
        LblStep2.Text                      = Loc.NtfyStep2;
        LblStep3.Text                      = Loc.NtfyStep3;
        LblNtfyTopic.Text                   = Loc.NtfyTopic;
        LblNtfyHint.Text                   = Loc.NtfyPlaceholder;
        LblNtfySecurityWarning.Text        = Loc.NtfySecurityWarning;
        ChkNtfySendFromThisPc.Content      = Loc.NtfySendFromThisPc;
        LblNtfySendFromThisPcHint.Text     = Loc.NtfySendFromThisPcHint;
        LblDisclaimer.Text                  = _vm.DisclaimerText;
        LblPollingInterval.Text             = Loc.PollingInterval;
        LblAutoUpdateSection.Text           = Loc.AutoUpdateSection;
        ChkAutoUpdateEnabled.Content        = Loc.AutoUpdateEnabledLabel;
        LblAutoUpdateHelp.Text              = Loc.AutoUpdateHelp;
        LblAutoUpdateCountdown.Text         = Loc.AutoUpdateCountdownSettingLabel;
        UpdateAutoUpdateCountdownLabel((int)SliderAutoUpdateCountdown.Value);
        LblLanguageSection.Text             = Loc.LanguageSection;
        LblUsageSyncTitle.Text              = Loc.UsageSyncTitle;
        ChkUsageSyncEnabled.Content         = Loc.UsageSyncEnabled;
        LblUsageSyncDescription.Text        = Loc.UsageSyncDescription;
        LblUsageSyncFolder.Text             = Loc.UsageSyncFolder;
        BtnUsageSyncBrowse.Content          = Loc.UsageSyncBrowse;
        UpdateUsageSyncStatusLabel();
        LblPcAlias.Text                     = Loc.PcAliasTitle;
        LblPcAliasHint.Text                 = Loc.PcAliasHint(Environment.MachineName);
        LblClaudeAccountAlias.Text          = Loc.ClaudeAccountAliasTitle;
        UpdateClaudeAccountAliasHint();
        LblMobileTitle.Text                 = Loc.MobileTitle;
        ChkMobileEnabled.Content            = Loc.MobileEnabled;
        LblMobileDescription.Text           = Loc.MobileDescription;
        ChkMobileLan.Content                = Loc.MobilePathLan;
        ChkMobileTailscale.Content          = Loc.MobilePathTailscale;
        ChkMobileCloudflare.Content         = Loc.MobilePathCloudflare;
        LblMobileCloudflareHint.Text        = Loc.MobileCloudflareHint;
        BtnCloudflareInstall.Content        = Loc.CloudflareInstall;
        BtnCloudflareAdvanced.Content       = Loc.CloudflareAdvanced;
        LblCloudflareNamedHint.Text         = Loc.CloudflareNamedHint(Services.Mobile.MobileLinkService.NormalizePort(_vm.Mobile.Server?.Options.Port ?? Services.Mobile.MobileProtocol.DefaultPort));
        LblCloudflareHostname.Text          = Loc.CloudflareHostname;
        LblCloudflareToken.Text             = Loc.CloudflareToken;
        BtnCloudflareTokenClear.Content     = Loc.CloudflareTokenClear;
        BtnMobileConnect.Content            = Loc.MobileConnectButton;
        UpdateMobileStatusLabel();
        LangItemSystem.Content              = Loc.LanguageSystem;
        LblTrayDisplayMode.Text             = Loc.TrayDisplayMode;
        ChkHideInactive.Content             = Loc.HideInactiveProviders;
        LblVisibleProviders.Text            = Loc.VisibleProviders;
        ChkVisibleClaude.Content            = "Claude";
        ChkVisibleCodex.Content             = "Codex";
        ChkVisibleOpenCode.Content          = "OpenCode";
        ChkVisibleAntigravity.Content       = "Antigravity";
        LblHmsKey.Text                      = Loc.HmsKeyTitle;
        LblHmsKeyHint.Text                  = Loc.HmsKeyHint;
        BtnHmsKeyClear.Content              = Loc.HmsKeyClear;
        LblConsoleCredits.Text              = Loc.ConsoleCreditsSection;
        LblConsoleCreditsHint.Text          = Loc.ConsoleCreditsHint;
        BtnConsoleConnect.Content           = Loc.ConsoleConnect;
        BtnConsoleDisconnect.Content        = Loc.ConsoleDisconnect;
        LblShowCredits.Text                 = Loc.ShowCredits;
        ChkShowClaudeExtraCredits.Content   = Loc.ShowClaudeExtraCredits;
        ChkShowConsoleCredits.Content       = Loc.ConsoleCredits;
        ChkShowCodexCredits.Content         = Loc.CodexCredits;
        ChkShowAntigravityCredits.Content   = Loc.ShowAntigravityCredits;
        LblShowCreditsHint.Text             = Loc.ShowCreditsHint;
        UpdateConsoleStatus();
        LblOpenCodeWeb.Text                 = Loc.OpenCodeWebLoginTitle;
        LblOpenCodeWebHint.Text             = Loc.OpenCodeWebSettingsHint;
        BtnOpenCodeWebDisconnect.Content    = Loc.ConsoleDisconnect;
        UpdateOpenCodeWebStatus();
        BtnHmsKeySave.Content               = Loc.HmsKeySave;
        UpdateHmsKeyStatus();

        // v1.27.0 표시 옵션 토글
        LblDisplayOptions.Text              = Loc.DisplayOptionsSection;
        ChkShowPlanBadge.Content            = Loc.ShowPlanBadge;
        ChkShowClaudeAccount.Content        = Loc.ShowClaudeAccount;
        LblShowClaudeAccountHint.Text       = Loc.ShowClaudeAccountHint;
        ChkShowSessionTitles.Content        = Loc.ShowSessionTitles;
        ChkShowAbsoluteResetTime.Content    = Loc.ShowAbsoluteResetTime;
        LblShowAbsoluteResetTimeHint.Text   = Loc.ShowAbsoluteResetTimeHint;
        ChkShowAntigravityThirdPartyQuota.Content   = Loc.AntigravityShowThirdPartyQuota;
        LblShowAntigravityThirdPartyQuotaHint.Text  = Loc.AntigravityShowThirdPartyQuotaHint;
        ChkKeepPopupAboveTaskbar.Content    = Loc.KeepPopupAboveTaskbar;
        LblKeepPopupAboveTaskbarHint.Text   = Loc.KeepPopupAboveTaskbarHint;
        LblUsagePanelOpacity.Text           = Loc.UsagePanelOpacity;
        LblUsagePanelOpacityHint.Text       = Loc.UsagePanelOpacityHint;
        TrayItemAuto.Content                = Loc.CurrentLang switch
        {
            "ko" => "자동",
            "zh" => "自动",
            "ja" => "自動",
            _ => "Auto"
        };
        TabGeneral.Header = Loc.CurrentLang switch
        {
            "ko" => "일반",
            "zh" => "常规",
            "ja" => "一般",
            _ => "General"
        };
        TabTray.Header = Loc.CurrentLang switch
        {
            "ko" => "트레이",
            "zh" => "托盘",
            "ja" => "トレイ",
            _ => "Tray"
        };
        TabAlerts.Header = Loc.CurrentLang switch
        {
            "ko" => "알림",
            "zh" => "提醒",
            "ja" => "通知",
            _ => "Alerts"
        };
        TabConnect.Header = Loc.TabConnect;
        LblPhoneAlertsTitle.Text   = Loc.PhoneAlertsTitle;
        LblPeerSyncTitle.Text      = Loc.PeerSyncTitle;
        LblPeerSyncDescription.Text = Loc.PeerSyncDescription;
        BtnPeerSyncCopy.Content    = Loc.PeerSyncCopyCode;
        LblPeerSyncPaste.Text      = Loc.PeerSyncPasteLabel;
        BtnPeerSyncJoin.Content    = Loc.PeerSyncJoin;
        UpdatePhoneAlertsStatus();
        UpdatePeerSyncList();

        // 날씨 탭
        TabWeather.Header = Loc.WeatherTab;
        ChkWeatherEnabled.Content                  = Loc.WeatherEnabled;
        ChkWeatherShowInTray.Content               = Loc.WeatherShowInTrayTooltip;
        LblWeatherLocation.Text                    = Loc.WeatherLocation;
        BtnWeatherSearch.Content                   = Loc.WeatherSearch;
        ChkWeatherDailyForecast.Content            = Loc.WeatherDailyForecast;
        LblWeatherDailyTime.Text                   = Loc.WeatherDailyForecastTime;
        ChkWeatherConditionAlerts.Content          = Loc.WeatherConditionAlerts;
        TxtWeatherSearch.ToolTip                    = Loc.WeatherSearchPlaceholder;
        LblWeatherRainThreshold.Text               = Loc.WeatherRainProbabilityThreshold;
        LblWeatherHeatThreshold.Text               = Loc.WeatherHighTemperatureThreshold;
        LblWeatherColdThreshold.Text               = Loc.WeatherLowTemperatureThreshold;
        LblWeatherWindThreshold.Text               = Loc.WeatherWindSpeedThreshold;
        ChkWeatherOfficialAlerts.Content           = Loc.WeatherOfficialAlerts;
        LblWeatherOfficialAlertsHint.Text          = Loc.WeatherOfficialAlertsHint;
        LblWeatherSourceSection.Text               = Loc.WeatherDataSource;
        LblWeatherForecastSource.Text              = Loc.WeatherForecastSource;
        LblWeatherForecastModel.Text               = Loc.WeatherForecastModel;
        LblWeatherSourceHint.Text                  = Loc.WeatherForecastSourceHint;
        PopulateWeatherSourceCombos();
        BtnWeatherUseCurrentLocation.ToolTip        = Loc.WeatherUseCurrentLocation;
        BtnTestWeather.Content                     = Loc.TestWeatherNotification;
        LblTestWeatherHint.Text                   = Loc.TestWeatherHint;

        // 새 ntfy 가이드 링크 — 이전 3줄 가이드를 단일 링크로 압축
        BtnNtfyDownload.Content = Loc.CurrentLang switch
        {
            "ko" => "ntfy 가이드 ↗",
            "zh" => "ntfy 指南 ↗",
            "ja" => "ntfy ガイド ↗",
            _ => "ntfy guide ↗"
        };

        // Footer "프로젝트 페이지"
        BtnProjectPage.Content = Loc.CurrentLang switch
        {
            "ko" => "프로젝트 페이지 ↗",
            "zh" => "项目页面 ↗",
            "ja" => "プロジェクトページ ↗",
            _ => "Project Page ↗"
        };

        // Footer "기본값 복원"
        BtnResetDefaults.Content = Loc.CurrentLang switch
        {
            "ko" => "기본값 복원",
            "zh" => "恢复默认",
            "ja" => "既定値に戻す",
            _ => "Reset defaults"
        };

        // 저장됨 인디케이터 툴팁 (시각적 ✓는 동일, 다국어 보조)
        LblSavedIndicator.ToolTip = Loc.CurrentLang switch
        {
            "ko" => "저장됨",
            "zh" => "已保存",
            "ja" => "保存済み",
            _ => "Saved"
        };
    }

    private void LoadValues()
    {
        _isLoadingValues = true;
        ChkEnabled.IsChecked          = _vm.NotificationsEnabled;
        ChkRateLimit.IsChecked        = _vm.NotifyRateLimit;
        ChkQuotaReset.IsChecked       = _vm.NotifyOnQuotaReset;
        Chk50.IsChecked               = _vm.Threshold50;
        Chk75.IsChecked               = _vm.Threshold75;
        Chk90.IsChecked               = _vm.Threshold90;
        Chk100.IsChecked              = _vm.Threshold100;
        TxtNtfyTopic.Text               = _vm.NtfyTopic;
        ChkNtfySendFromThisPc.IsChecked = _vm.NtfySendFromThisPc;
        ChkStartWithWindows.IsChecked   = IsStartupEnabled();
        ChkUsageSyncEnabled.IsChecked    = _vm.UsageSyncEnabled;
        TxtUsageSyncFolder.Text          = _vm.UsageSyncFolderPath;
        UpdateUsageSyncStatusLabel();
        ChkMobileEnabled.IsChecked       = _vm.MobileEnabled;
        ChkMobileLan.IsChecked           = _vm.MobileLan;
        ChkMobileTailscale.IsChecked     = _vm.MobileTailscale;
        ChkMobileCloudflare.IsChecked    = _vm.MobileCloudflare;
        TxtCloudflareHostname.Text       = _vm.MobileCloudflareHostname;
        TxtPcAlias.Text                  = _vm.PcAlias;
        UpdateClaudeAccountAliasField(force: true);
        // 고정 주소를 이미 쓰고 있으면 펼쳐 둔다 — 넣어 둔 값이 숨어 있으면 "왜 임시 주소가 아니지?" 를 찾기 어렵다.
        PanelCloudflareNamed.Visibility  = HasNamedTunnelSettings() ? Visibility.Visible : Visibility.Collapsed;
        UpdateMobileStatusLabel();
        SliderPolling.Value = _vm.PollingIntervalMinutes > 0 ? _vm.PollingIntervalMinutes : 2;
        UpdatePollingLabel((int)SliderPolling.Value);
        ChkAutoUpdateEnabled.IsChecked   = _vm.AutoUpdateEnabled;
        SliderAutoUpdateCountdown.Value  = _vm.AutoUpdateCountdownSeconds;
        UpdateAutoUpdateCountdownLabel(_vm.AutoUpdateCountdownSeconds);
        UpdateTrayAutoHelp();

        // Load Tray Display Mode
        foreach (ComboBoxItem item in CmbTrayDisplayMode.Items)
        {
            if (item.Tag?.ToString() == _vm.TrayDisplayMode)
            {
                CmbTrayDisplayMode.SelectedItem = item;
                break;
            }
        }
        if (CmbTrayDisplayMode.SelectedItem == null)
            CmbTrayDisplayMode.SelectedItem = TrayItemAuto;

        // Load Language
        var savedLang = _vm.SelectedLanguage ?? "system";
        foreach (ComboBoxItem item in CmbLanguage.Items)
        {
            if (item.Tag?.ToString() == savedLang)
            {
                CmbLanguage.SelectedItem = item;
                break;
            }
        }
        if (CmbLanguage.SelectedItem == null)
            CmbLanguage.SelectedItem = LangItemSystem;

        ChkHideInactive.IsChecked = _vm.HideInactiveProviders;

        ChkVisibleClaude.IsChecked   = _vm.IsClaudeEnabled;
        ChkVisibleCodex.IsChecked    = _vm.IsCodexEnabled;
        ChkVisibleOpenCode.IsChecked = _vm.IsOpenCodeEnabled;
        ChkVisibleAntigravity.IsChecked = _vm.IsAntigravityEnabled;

        ChkShowPlanBadge.IsChecked         = _vm.ShowPlanBadge;
        ChkShowClaudeAccount.IsChecked     = _vm.ShowClaudeAccount;
        ChkShowSessionTitles.IsChecked     = _vm.ShowSessionTitles;
        ChkShowAbsoluteResetTime.IsChecked = _vm.ShowAbsoluteResetTime;
        ChkShowAntigravityThirdPartyQuota.IsChecked = _vm.ShowAntigravityThirdPartyQuota;
        ChkShowClaudeExtraCredits.IsChecked = _vm.ShowClaudeExtraCredits;
        ChkShowConsoleCredits.IsChecked     = _vm.ShowConsoleCredits;
        ChkShowCodexCredits.IsChecked       = _vm.ShowCodexCredits;
        ChkShowAntigravityCredits.IsChecked = _vm.ShowAntigravityCredits;
        ChkKeepPopupAboveTaskbar.IsChecked = _vm.KeepPopupAboveTaskbar;
        SliderUsagePanelOpacity.Value      = _vm.UsagePanelOpacity > 0 ? Math.Clamp(_vm.UsagePanelOpacity, 0.5, 1.0) : 0.94;

        // Weather
        ChkWeatherEnabled.IsChecked          = _vm.WeatherEnabled;
        ChkWeatherShowInTray.IsChecked       = _vm.WeatherShowInTrayTooltip;
        ChkWeatherDailyForecast.IsChecked    = _vm.WeatherDailyForecastEnabled;
        TxtWeatherDailyTime.Text             = _vm.WeatherDailyForecastTime;
        ChkWeatherConditionAlerts.IsChecked  = _vm.WeatherConditionAlertsEnabled;
        TxtWeatherRainThreshold.Text         = _vm.WeatherRainProbabilityThreshold.ToString();
        TxtWeatherHeatThreshold.Text         = _vm.WeatherHighTemperatureThresholdC.ToString();
        TxtWeatherColdThreshold.Text         = _vm.WeatherLowTemperatureThresholdC.ToString();
        TxtWeatherWindThreshold.Text         = _vm.WeatherWindSpeedThresholdKmh.ToString();
        ChkWeatherOfficialAlerts.IsChecked   = _vm.WeatherOfficialAlertsEnabled;
        SelectComboByTag(CmbWeatherForecastSource, _vm.WeatherForecastSource);
        SelectComboByTag(CmbWeatherForecastModel, _vm.WeatherForecastModel);
        UpdateWeatherModelAvailability();
        UpdateWeatherLocationLabel();

        UpdateTrayModeAvailability();

        _isLoadingValues = false;
    }

    private void UpdatePollingLabel(int minutes)
    {
        TxtPollingValue.Text = minutes == 1 ? "1 min" : $"{minutes} min";
    }

    private void UpdateAutoUpdateCountdownLabel(int seconds)
    {
        if (TxtAutoUpdateCountdownValue == null) return;
        TxtAutoUpdateCountdownValue.Text = Loc.SecondsValue(seconds);
    }

    private void Setting_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingValues) return;

        _vm.NotificationsEnabled  = ChkEnabled.IsChecked == true;
        _vm.NotifyRateLimit       = ChkRateLimit.IsChecked == true;
        _vm.NotifyOnQuotaReset    = ChkQuotaReset.IsChecked == true;
        _vm.Threshold50           = Chk50.IsChecked == true;
        _vm.Threshold75           = Chk75.IsChecked == true;
        _vm.Threshold90           = Chk90.IsChecked == true;
        _vm.Threshold100          = Chk100.IsChecked == true;
        _vm.NtfySendFromThisPc    = ChkNtfySendFromThisPc.IsChecked == true;
        _vm.AutoUpdateEnabled     = ChkAutoUpdateEnabled.IsChecked == true;
        _vm.UsageSyncEnabled      = ChkUsageSyncEnabled.IsChecked == true;
        _vm.UsageSyncFolderPath   = TxtUsageSyncFolder.Text.Trim();
        _vm.MobileEnabled         = ChkMobileEnabled.IsChecked == true;
        _vm.MobileLan             = ChkMobileLan.IsChecked == true;
        _vm.MobileTailscale       = ChkMobileTailscale.IsChecked == true;
        _vm.MobileCloudflare      = ChkMobileCloudflare.IsChecked == true;
        _vm.MobileCloudflareHostname = TxtCloudflareHostname.Text.Trim();
        _vm.PcAlias = Services.PcName.Clean(TxtPcAlias.Text, Services.PcName.MaxAliasLength);
        // 토큰 칸이 비어 있으면 저장된 토큰을 그대로 둔다(칸은 보안상 저장값을 다시 보여 주지 않는다). 지우기는 전용 버튼으로.
        if (PwdCloudflareToken.Password.Trim() is { Length: > 0 } newToken)
        {
            _vm.MobileCloudflareTokenProtected = Services.Mobile.MobileSecret.Protect(newToken);
            PwdCloudflareToken.Clear();
        }
        // 100milionseek 키는 여기서 읽지 않는다 — [저장]·Enter 로만 저장한다(#311, SaveHmsKey).
        // 다른 설정을 바꾸는 것만으로 입력 중인 키가 저장·조회되면 안 된다.
        UpdateHmsKeyStatus();

        if (CmbTrayDisplayMode.SelectedItem is ComboBoxItem modeItem)
            _vm.TrayDisplayMode = modeItem.Tag?.ToString() ?? UsageProviderKind.Auto;

        UpdateUsageSyncStatusLabel();
        UpdateTrayAutoHelp();
        _vm.HideInactiveProviders = ChkHideInactive.IsChecked == true;

        _vm.IsClaudeEnabled   = ChkVisibleClaude.IsChecked == true;
        _vm.IsCodexEnabled    = ChkVisibleCodex.IsChecked == true;
        _vm.IsOpenCodeEnabled = ChkVisibleOpenCode.IsChecked == true;
        _vm.IsAntigravityEnabled = ChkVisibleAntigravity.IsChecked == true;

        _vm.ShowPlanBadge         = ChkShowPlanBadge.IsChecked == true;
        _vm.ShowClaudeAccount     = ChkShowClaudeAccount.IsChecked == true;
        _vm.ShowSessionTitles     = ChkShowSessionTitles.IsChecked == true;
        _vm.ShowAbsoluteResetTime = ChkShowAbsoluteResetTime.IsChecked == true;
        _vm.ShowAntigravityThirdPartyQuota = ChkShowAntigravityThirdPartyQuota.IsChecked == true;
        _vm.ShowClaudeExtraCredits = ChkShowClaudeExtraCredits.IsChecked == true;
        _vm.ShowConsoleCredits     = ChkShowConsoleCredits.IsChecked == true;
        _vm.ShowCodexCredits       = ChkShowCodexCredits.IsChecked == true;
        _vm.ShowAntigravityCredits = ChkShowAntigravityCredits.IsChecked == true;
        _vm.KeepPopupAboveTaskbar = ChkKeepPopupAboveTaskbar.IsChecked == true;
        _vm.UsagePanelOpacity     = Math.Clamp(SliderUsagePanelOpacity.Value, 0.5, 1.0);

        _vm.WeatherEnabled              = ChkWeatherEnabled.IsChecked == true;
        _vm.WeatherShowInTrayTooltip    = ChkWeatherShowInTray.IsChecked == true;
        _vm.WeatherDailyForecastEnabled = ChkWeatherDailyForecast.IsChecked == true;
        _vm.WeatherConditionAlertsEnabled = ChkWeatherConditionAlerts.IsChecked == true;
        _vm.WeatherOfficialAlertsEnabled  = ChkWeatherOfficialAlerts.IsChecked == true;

        UpdateTrayModeAvailability();
        _vm.SaveSettingsCommand.Execute(null);
        UpdateMobileStatusLabel();
        FlashSavedIndicator();
        _ = _vm.RefreshAsync();
    }

    /// <summary>
    /// 휴대폰 연동 줄의 상태 문구와 하위 체크박스 활성 여부. 서버 바인딩은 백그라운드에서 끝나므로
    /// 여기 문구는 "지금 아는 것" 만 보이고, 자세한 경로·QR 은 연결 창에서 실시간으로 보인다.
    /// </summary>
    private void UpdateMobileStatusLabel()
    {
        var enabled = ChkMobileEnabled.IsChecked == true;
        ChkMobileLan.IsEnabled = enabled;
        ChkMobileTailscale.IsEnabled = enabled;
        ChkMobileCloudflare.IsEnabled = enabled;
        BtnMobileConnect.IsEnabled = enabled;
        var devices = _vm.Mobile.Devices?.List().Count ?? 0;
        LblMobileStatus.Text = enabled ? Loc.MobileStatusPaired(devices) : Loc.MobileStatusOff;
        UpdateCloudflareStatus();
    }

    private bool HasNamedTunnelSettings() =>
        !string.IsNullOrWhiteSpace(_vm.MobileCloudflareHostname) || !string.IsNullOrEmpty(_vm.MobileCloudflareTokenProtected);

    /// <summary>
    /// Cloudflare 줄(#225): 켜졌을 때만 설명·상태·고정 주소 칸을 보인다. 상태는 터널 커넥터가 실제로 보고한 것
    /// (여는 중·열림 주소·미설치·오류)을 그대로 보여 준다 — "켰는데 왜 안 되지?" 를 이 줄에서 바로 알 수 있게.
    /// </summary>
    private void UpdateCloudflareStatus()
    {
        var on = ChkMobileEnabled.IsChecked == true && ChkMobileCloudflare.IsChecked == true;
        PanelCloudflare.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        LblCloudflareTokenSaved.Text = string.IsNullOrEmpty(_vm.MobileCloudflareTokenProtected) ? "" : Loc.CloudflareTokenSaved;
        BtnCloudflareTokenClear.Visibility = string.IsNullOrEmpty(_vm.MobileCloudflareTokenProtected) ? Visibility.Collapsed : Visibility.Visible;
        if (!on) return;

        var status = _vm.Mobile.Tunnel.Status();
        if (_cloudflareInstallMessage is { } message)
        {
            LblCloudflareStatus.Text = message;
        }
        else
        {
            LblCloudflareStatus.Text = status?.State switch
            {
                Services.Mobile.CloudflareStatus.Running => Loc.CloudflareRunning(status.Hostname ?? "", status.Mode == Services.Mobile.CloudflareStatus.Quick),
                Services.Mobile.CloudflareStatus.NotInstalled => Loc.CloudflareNotInstalled,
                Services.Mobile.CloudflareStatus.Error => Loc.CloudflareError(status.Detail),
                _ => Loc.CloudflareStarting,
            };
        }
        BtnCloudflareInstall.Visibility = status?.State == Services.Mobile.CloudflareStatus.NotInstalled && !_cloudflareInstalling
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool _cloudflareInstalling;
    private string? _cloudflareInstallMessage;

    /// <summary>winget 으로 cloudflared 를 설치한다. 설치되면 터널 루프가 1분 안에 스스로 찾아 연다(다시 켤 필요 없음).</summary>
    private async void BtnCloudflareInstall_Click(object sender, RoutedEventArgs e)
    {
        if (_cloudflareInstalling) return;
        _cloudflareInstalling = true;
        _cloudflareInstallMessage = Loc.CloudflareInstalling;
        UpdateCloudflareStatus();
        try
        {
            var error = await Services.Mobile.CloudflareTunnel.InstallWithWingetAsync();
            _cloudflareInstallMessage = error is null ? Loc.CloudflareInstalled : Loc.CloudflareInstallFailed(error);
        }
        finally
        {
            _cloudflareInstalling = false;
            if (!_disposed) UpdateCloudflareStatus();
        }
    }

    private void BtnCloudflareAdvanced_Click(object sender, RoutedEventArgs e) =>
        PanelCloudflareNamed.Visibility = PanelCloudflareNamed.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void CloudflareField_LostFocus(object sender, RoutedEventArgs e)
    {
        // 값이 그대로면 저장하지 않는다 — 칸을 지나가기만 해도 터널이 다시 시작되면 Quick Tunnel 주소가 바뀐다.
        var hostnameChanged = TxtCloudflareHostname.Text.Trim() != _vm.MobileCloudflareHostname;
        if (hostnameChanged || PwdCloudflareToken.Password.Trim().Length > 0) Setting_Changed(sender, e);
    }

    /// <summary>
    /// PC 이름 칸을 떠날 때 저장한다(#271). 값이 그대로면 저장하지 않는다 — 다른 칸의 LostFocus 와 같은 규칙.
    /// 저장한 뒤 정리된 값(공백 정리)을 칸에 다시 보여 준다.
    /// </summary>
    private void PcAlias_LostFocus(object sender, RoutedEventArgs e)
    {
        if (Services.PcName.Clean(TxtPcAlias.Text, Services.PcName.MaxAliasLength) == _vm.PcAlias) return;
        Setting_Changed(sender, e);
        TxtPcAlias.Text = _vm.PcAlias;
    }

    private void PcAlias_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        PcAlias_LostFocus(sender, e);
        e.Handled = true;
    }

    /// <summary>
    /// Claude 계정 별명 칸을 떠날 때·Enter·창이 숨을 때 저장한다(#307). 지금 로그인한 계정에만 붙고, 값이 그대로면 저장하지 않는다.
    /// 저장은 다른 칸과 같이 Setting_Changed — 곧바로 새로고침해 휴대폰 계정 카드에도 새 이름이 간다.
    /// </summary>
    private void CommitClaudeAccountAlias(object sender, RoutedEventArgs e)
    {
        if (_isLoadingValues || !_vm.CanEditClaudeAccountAlias) return;
        if (_vm.SetClaudeAccountAlias(TxtClaudeAccountAlias.Text)) Setting_Changed(sender, e);
        TxtClaudeAccountAlias.Text = _vm.ClaudeAccountAlias;
    }

    private void ClaudeAccountAlias_LostFocus(object sender, RoutedEventArgs e) => CommitClaudeAccountAlias(sender, e);

    private void ClaudeAccountAlias_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        CommitClaudeAccountAlias(sender, e);
        e.Handled = true;
    }

    private void UpdateHmsKeyStatus()
    {
        var saved = !string.IsNullOrEmpty(_vm.HmsApiKeyProtected);
        LblHmsKeySaved.Text = saved ? Loc.HmsKeySaved : "";
        BtnHmsKeyClear.Visibility = saved ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>[저장]·Enter — 새 키를 넣었을 때만 저장한다(#311). 저장은 <see cref="Setting_Changed"/> 가 암호화해 넣는다.</summary>
    private void SaveHmsKey(object sender, RoutedEventArgs e)
    {
        if (_isLoadingValues || PwdHmsKey.Password.Trim() is not { Length: > 0 } newKey) return;
        // 칸은 저장값을 다시 보여 주지 않는다 — 암호화해 넣고 바로 비운다. 지우기는 전용 버튼으로.
        _vm.HmsApiKeyProtected = Services.Mobile.MobileSecret.Protect(newKey);
        PwdHmsKey.Clear();
        Setting_Changed(sender, e);
        LblHmsKeySaved.Text = Loc.HmsKeyJustSaved;
    }

    private void BtnHmsKeySave_Click(object sender, RoutedEventArgs e) => SaveHmsKey(sender, e);

    private void HmsKey_PasswordChanged(object sender, RoutedEventArgs e) =>
        BtnHmsKeySave.IsEnabled = PwdHmsKey.Password.Trim().Length > 0;

    private void HmsKey_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        SaveHmsKey(sender, e);
        e.Handled = true;
    }

    private void BtnHmsKeyClear_Click(object sender, RoutedEventArgs e)
    {
        _vm.HmsApiKeyProtected = "";
        PwdHmsKey.Clear();
        Setting_Changed(sender, e);
    }

    private bool _consoleConnecting;
    private string? _consoleError;

    private void UpdateConsoleStatus()
    {
        var connected = _vm.IsConsoleCreditsConnected;
        LblConsoleStatus.Text = _consoleConnecting ? Loc.ConsoleConnecting
            : _consoleError ?? (connected ? _vm.ConsoleCreditsLastError ?? Loc.ConsoleConnected : Loc.ConsoleNotConnected);
        BtnConsoleConnect.IsEnabled = !_consoleConnecting;
        BtnConsoleConnect.Content = connected ? Loc.ConsoleCreditsReconnect : Loc.ConsoleConnect;
        BtnConsoleDisconnect.Visibility = connected && !_consoleConnecting ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// Console 로그인 창을 연다(#354). 로그인 창이 앞으로 오는 동안 설정 창이 비활성으로 숨지 않게 대화상자처럼 다룬다.
    /// </summary>
    private async void BtnConsoleConnect_Click(object sender, RoutedEventArgs e)
    {
        if (_consoleConnecting) return;
        _consoleConnecting = true;
        _consoleError = null;
        _nativeDialogOpen = true;
        UpdateConsoleStatus();
        try
        {
            _consoleError = await _vm.ConnectConsoleCreditsAsync();
        }
        finally
        {
            _nativeDialogOpen = false;
            _consoleConnecting = false;
            if (!_disposed)
            {
                UpdateConsoleStatus();
                Activate();
            }
        }
    }

    private async void BtnConsoleDisconnect_Click(object sender, RoutedEventArgs e)
    {
        _consoleError = null;
        await _vm.DisconnectConsoleCreditsAsync();
        if (!_disposed) UpdateConsoleStatus();
    }

    private bool _openCodeWebConnecting;

    /// <summary>OpenCode 웹 연결 상태 줄(#118) — 상태 문구는 Console 연결과 같은 말(연결됨·연결 안 됨)을 쓴다.</summary>
    private void UpdateOpenCodeWebStatus()
    {
        var openCode = _vm.OpenCodeVm;
        var connected = openCode.IsWebConnected;
        var connecting = _openCodeWebConnecting || openCode.IsWebLoginRunning;
        LblOpenCodeWebStatus.Text = connecting ? Loc.ConsoleConnecting
            : !string.IsNullOrEmpty(openCode.WebLoginError) ? openCode.WebLoginError
            : connected ? Loc.ConsoleConnected : Loc.ConsoleNotConnected;
        BtnOpenCodeWebConnect.IsEnabled = !connecting;
        BtnOpenCodeWebConnect.Content = connected ? Loc.ConsoleCreditsReconnect : Loc.OpenCodeConnectWeb;
        BtnOpenCodeWebDisconnect.Visibility = connected && !connecting ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// OpenCode 로그인 창을 연다(#118). 팝업의 로그인 버튼과 같은 경로이고, Console 연결처럼 로그인 창이 앞으로 오는 동안
    /// 설정 창이 비활성으로 숨지 않게 한다. 연결되면 바로 새로 읽어 팝업·동기화·휴대폰에도 반영한다.
    /// </summary>
    private async void BtnOpenCodeWebConnect_Click(object sender, RoutedEventArgs e)
    {
        if (_openCodeWebConnecting || _vm.OpenCodeVm.IsWebLoginRunning) return;
        _openCodeWebConnecting = true;
        _nativeDialogOpen = true;
        UpdateOpenCodeWebStatus();
        var connected = false;
        try
        {
            connected = await _vm.OpenCodeVm.ConnectWebUsageAsync();
        }
        finally
        {
            _nativeDialogOpen = false;
            _openCodeWebConnecting = false;
            if (!_disposed)
            {
                UpdateOpenCodeWebStatus();
                Activate();
            }
        }
        if (connected) await _vm.RefreshAsync();
    }

    private async void BtnOpenCodeWebDisconnect_Click(object sender, RoutedEventArgs e)
    {
        await _vm.OpenCodeVm.DisconnectWebUsageAsync();
        if (!_disposed) UpdateOpenCodeWebStatus();
    }

    private void BtnCloudflareTokenClear_Click(object sender, RoutedEventArgs e)
    {
        _vm.MobileCloudflareTokenProtected = "";
        PwdCloudflareToken.Clear();
        Setting_Changed(sender, e);
    }

    /// <summary>서버 상태·기기 목록·PC 동기화 연결이 바뀌면(스레드풀에서 올 수 있다) 연결 탭과 알림 상태를 다시 그린다.</summary>
    private void OnMobileChanged() => Dispatcher.BeginInvoke(() =>
    {
        if (_disposed) return;
        // 터널 주소가 열리면 설치 진행 문구 대신 실제 상태를 보인다.
        if (!_cloudflareInstalling && _vm.Mobile.Tunnel.Status()?.State == Services.Mobile.CloudflareStatus.Running)
            _cloudflareInstallMessage = null;
        UpdateMobileStatusLabel();
        UpdatePeerSyncList();
        UpdatePhoneAlertsStatus();
    });

    /// <summary>
    /// 알림 탭의 "휴대폰 알림" 상태. 앱 푸시가 등록된 휴대폰이 있으면 그쪽이 기본 경로이고 ntfy 토픽은 대체 경로임을 알린다(#222).
    /// </summary>
    private void UpdatePhoneAlertsStatus()
    {
        var phones = _vm.Mobile.Devices?.List().Count(d => d.HasPush) ?? 0;
        LblPhoneAlertsStatus.Text = _vm.Mobile.HasTargets ? Loc.PhoneAlertsViaApp(phones) : Loc.PhoneAlertsNoApp;
    }

    /// <summary>
    /// 연결 탭의 PC 목록 — 이 PC 가 코드로 연결한 PC(해제 가능)와, 다른 PC 가 이 PC 에 연결해 둔 것(이 PC 에서 해제 가능).
    /// </summary>
    private void UpdatePeerSyncList()
    {
        var rows = new List<PeerRow>();
        foreach (var p in _vm.Mobile.Peers.Status())
        {
            var detail = p.Connected
                ? Loc.PeerSyncConnected(p.Via ?? "")
                : p.LastError == "revoked" ? Loc.PeerSyncRevoked : Loc.PeerSyncNotConnected;
            rows.Add(new PeerRow("out:" + p.Peer.PcId, p.Peer.PcName, detail,
                p.Connected ? ConnectedDot : p.LastError == "revoked" ? ErrorDot : IdleDot, Loc.PeerSyncRemove));
        }
        foreach (var d in _vm.Mobile.Devices?.List().Where(d => d.Kind == Services.Mobile.MobileDeviceKind.Pc) ?? [])
            rows.Add(new PeerRow("in:" + d.DeviceId, d.Name, Loc.PeerSyncIncoming, IdleDot, Loc.PeerSyncRemove));
        PeerSyncList.ItemsSource = rows;
    }

    private static readonly System.Windows.Media.Brush ConnectedDot = Frozen(0x10, 0xB9, 0x81);
    private static readonly System.Windows.Media.Brush IdleDot = Frozen(0x5A, 0x5F, 0x7A);
    private static readonly System.Windows.Media.Brush ErrorDot = Frozen(0xEF, 0x44, 0x44);

    private static System.Windows.Media.Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private sealed record PeerRow(string Key, string Title, string Detail, System.Windows.Media.Brush Dot, string RemoveLabel);

    /// <summary>
    /// 이 PC 의 동기화 코드를 클립보드에 복사한다. 휴대폰 QR 과 같은 일회용 코드라(5분·1회용) 받는 PC 가 바로 붙여 넣어야 한다.
    /// 연결이 꺼져 있거나 열린 경로가 없으면 코드를 만들 수 없다 — 다른 PC 가 이 PC 에 닿아야 하기 때문이다.
    /// </summary>
    private void BtnPeerSyncCopy_Click(object sender, RoutedEventArgs e)
    {
        var code = _vm.Mobile.CreateSyncCode();
        if (code is null)
        {
            ShowPeerResult(LblPeerSyncCopyResult, Loc.PeerSyncCodeUnavailable);
            return;
        }
        try
        {
            System.Windows.Clipboard.SetText(code);
            ShowPeerResult(LblPeerSyncCopyResult, Loc.PeerSyncCopied);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            ShowPeerResult(LblPeerSyncCopyResult, Loc.PeerSyncCopyFailed);
        }
    }

    private async void BtnPeerSyncJoin_Click(object sender, RoutedEventArgs e)
    {
        var code = TxtPeerSyncCode.Text;
        if (string.IsNullOrWhiteSpace(code)) return;
        BtnPeerSyncJoin.IsEnabled = false;
        ShowPeerResult(LblPeerSyncJoinResult, Loc.PeerSyncJoining);
        try
        {
            var name = await _vm.Mobile.Peers.JoinAsync(code);
            TxtPeerSyncCode.Text = "";
            ShowPeerResult(LblPeerSyncJoinResult, Loc.PeerSyncJoined(name));
            _vm.Mobile.Peers.Reconcile();
            _ = _vm.RefreshAsync();
        }
        catch (Services.Mobile.PeerJoinException ex)
        {
            ShowPeerResult(LblPeerSyncJoinResult, ex.Code switch
            {
                "not_a_code" => Loc.PeerSyncErrNotACode,
                "self" => Loc.PeerSyncErrSelf,
                "code_expired" => Loc.PeerSyncErrExpired,
                "locked" => Loc.PeerSyncErrLocked,
                _ => Loc.PeerSyncErrInvalid,
            });
        }
        catch (Exception ex)
        {
            ShowPeerResult(LblPeerSyncJoinResult, Loc.PeerSyncErrUnreachable(ex.Message));
        }
        finally
        {
            BtnPeerSyncJoin.IsEnabled = true;
            UpdatePeerSyncList();
        }
    }

    private void BtnPeerSyncRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string key }) return;
        if (key.StartsWith("out:", StringComparison.Ordinal)) _ = _vm.Mobile.Peers.Remove(key[4..]); // 상대 PC 에 알리는 건 기다리지 않는다
        else if (key.StartsWith("in:", StringComparison.Ordinal)) _vm.Mobile.Devices?.Revoke(key[3..]);
        UpdatePeerSyncList();
    }

    private static void ShowPeerResult(TextBlock label, string text)
    {
        label.Text = text;
        label.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void BtnMobileConnect_Click(object sender, RoutedEventArgs e)
    {
        var window = new MobileConnectWindow(_vm.Mobile) { Owner = this };
        window.ShowDialog();
        UpdateMobileStatusLabel();
    }

    private void UpdateUsageSyncStatusLabel()
    {
        _vm.RefreshUsageSyncStatus();
        LblUsageSyncStatus.Text = _vm.UsageSyncStatusLabel;
    }

    /// <summary>
    /// WinForms 대화상자를 이 창을 주인으로 띄운다(#333) — 대화상자가 설정 창 위에 머물고, 떠 있는 동안 설정 창이 숨지 않는다.
    /// </summary>
    internal T WithNativeDialog<T>(Func<Forms.IWin32Window, T> show)
    {
        _nativeDialogOpen = true;
        try
        {
            return show(new OwnerHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle));
        }
        finally
        {
            _nativeDialogOpen = false;
        }
    }

    private sealed class OwnerHandle(IntPtr handle) : Forms.IWin32Window
    {
        public IntPtr Handle { get; } = handle;
    }

    private void BtnUsageSyncBrowse_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = Loc.UsageSyncBrowseDialogTitle,
            SelectedPath = TxtUsageSyncFolder.Text.Trim(),
            UseDescriptionForTitle = true,
        };

        if (WithNativeDialog(owner => dialog.ShowDialog(owner)) != Forms.DialogResult.OK)
            return;

        TxtUsageSyncFolder.Text = dialog.SelectedPath;
        Setting_Changed(sender, e);
    }

    private void TxtUsageSyncFolder_LostFocus(object sender, RoutedEventArgs e)
    {
        SaveUsageSyncFolderFromText();
    }

    private void TxtUsageSyncFolder_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter)
            return;

        SaveUsageSyncFolderFromText();
        e.Handled = true;
    }

    private void SaveUsageSyncFolderFromText()
    {
        if (_isLoadingValues) return;

        _vm.UsageSyncFolderPath = TxtUsageSyncFolder.Text.Trim();
        UpdateUsageSyncStatusLabel();
        _vm.SaveSettingsCommand.Execute(null);
        FlashSavedIndicator();
        _ = _vm.RefreshAsync();
    }

    private void NumberValidationTextBox(object sender, System.Windows.Input.TextCompositionEventArgs e)
    {
        Regex regex = new("[^0-9]+");
        e.Handled = regex.IsMatch(e.Text);
    }

    private void TxtNtfyTopic_LostFocus(object sender, RoutedEventArgs e)
    {
        if (ValidateAndSaveNtfyTopic())
            _vm.SaveSettingsCommand.Execute(null);
    }

    private void TxtNtfyTopic_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            if (ValidateAndSaveNtfyTopic())
                _vm.SaveSettingsCommand.Execute(null);
            e.Handled = true;
        }
    }

    private static readonly Regex ValidTopicChars = new(@"^[a-z0-9_\-@.]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private bool ValidateAndSaveNtfyTopic()
    {
        var topic = TxtNtfyTopic.Text.Trim();

        if (string.IsNullOrEmpty(topic))
        {
            LblNtfySecurityWarning.Visibility = Visibility.Collapsed;
            _vm.NtfyTopic = "";
            return true;
        }

        if (!ValidTopicChars.IsMatch(topic))
        {
            LblNtfySecurityWarning.Text = Loc.NtfyTopicInvalidChars;
            LblNtfySecurityWarning.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(239, 68, 68));
            LblNtfySecurityWarning.Visibility = Visibility.Visible;
            return false;
        }

        if (topic.Length < 20)
        {
            LblNtfySecurityWarning.Text = Loc.NtfyTopicTooShort;
            LblNtfySecurityWarning.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(251, 191, 36));
            LblNtfySecurityWarning.Visibility = Visibility.Visible;
            return false;
        }

        LblNtfySecurityWarning.Visibility = Visibility.Collapsed;
        _vm.NtfyTopic = topic;
        return true;
    }

    private async void BtnTestNotification_Click(object sender, RoutedEventArgs e)
    {
        var hasNtfy = !string.IsNullOrWhiteSpace(_vm.NtfyTopic);
        var sendsNtfyFromThisPc = hasNtfy && _vm.NtfySendFromThisPc;

        var original = BtnTestNotification.Content;
        BtnTestNotification.IsEnabled = false;

        var result = await _vm.SendTestNotificationAsync();
        BtnTestNotification.Content = result.AppPush == Services.Mobile.AppPushResult.Delivered
            ? Loc.TestNotificationSentApp
            : result.NtfyAttempted
            ? result.NtfySucceeded ? Loc.TestNotificationSent : Loc.TestNotificationFailedNtfy
            : hasNtfy && !sendsNtfyFromThisPc
                ? Loc.TestNotificationSentNtfyDisabled
                : Loc.TestNotificationSentNoNtfy;

        await Task.Delay(AppConstants.UiFeedbackDelayMs);
        BtnTestNotification.Content = original;
        BtnTestNotification.IsEnabled = true;
    }

    private async void BtnTestWeather_Click(object sender, RoutedEventArgs e)
    {
        var original = BtnTestWeather.Content;
        BtnTestWeather.IsEnabled = false;

        var error = await _vm.SendTestWeatherNotificationAsync();
        if (error != null)
        {
            BtnTestWeather.Content = error;
            await Task.Delay(AppConstants.UiFeedbackDelayMs);
            BtnTestWeather.Content = original;
        }
        else
        {
            BtnTestWeather.Content = "✓";
            await Task.Delay(AppConstants.UiFeedbackDelayMs);
            BtnTestWeather.Content = original;
        }

        BtnTestWeather.IsEnabled = true;
    }

    private void StartWithWindows_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingValues) return;

        var enable = ChkStartWithWindows.IsChecked == true;
        SetStartup(enable);
        _vm.StartWithWindows = enable;
        _vm.SaveSettingsCommand.Execute(null);
    }

    private void BtnNtfyDownload_Click(object sender, RoutedEventArgs e)
    {
        const string GuideUrl = "https://github.com/jeiel85/claude-usage-tray-windows#ntfy-guide";
        Process.Start(new ProcessStartInfo(GuideUrl) { UseShellExecute = true });
    }

    private void CmbLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingValues) return;
        if (CmbLanguage.SelectedItem is ComboBoxItem item && item.Tag?.ToString() is string langCode)
        {
            _vm.SelectedLanguage = langCode;
            Loc.SetLanguage(langCode);
            _vm.SaveSettingsCommand.Execute(null);
        }
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Hide();

    private void SliderPolling_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
    {
        if (_vm == null || _isLoadingValues) return;

        int minutes = (int)SliderPolling.Value;
        UpdatePollingLabel(minutes);
        _vm.PollingIntervalMinutes = minutes;
        _vm.ApplyPollingInterval();
        ScheduleSliderSave();
    }

    private void SliderAutoUpdateCountdown_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
    {
        // XAML 로딩 중에는 _vm 이 아직 없을 수 있다 (v1.33.x 투명도 슬라이더 회귀와 같은 경로).
        if (_vm == null || _isLoadingValues) return;

        int seconds = (int)SliderAutoUpdateCountdown.Value;
        UpdateAutoUpdateCountdownLabel(seconds);
        _vm.AutoUpdateCountdownSeconds = seconds;
        ScheduleSliderSave();
    }

    private void ScheduleSliderSave()
    {
        _sliderSaveDebounce.Stop();
        _sliderSaveDebounce.Start();
    }

    /// <summary>미뤄 둔 슬라이더 저장이 있으면 지금 한다(조용해졌을 때·창이 숨을 때·닫을 때).</summary>
    internal void FlushPendingSliderSave()
    {
        if (!_sliderSaveDebounce.IsEnabled) return;
        _sliderSaveDebounce.Stop();
        _vm.SaveSettingsCommand.Execute(null);
    }

    private void UpdateTrayAutoHelp()
    {
        if (LblTrayAutoHelp == null) return;

        bool isAuto = _vm.TrayDisplayMode == UsageProviderKind.Auto;
        if (!isAuto)
        {
            LblTrayAutoHelp.Visibility = Visibility.Collapsed;
            return;
        }

        string providerName = _vm.EffectiveTrayProvider switch
        {
            UsageProviderKind.Claude => "Claude",
            UsageProviderKind.Codex => "Codex",
            UsageProviderKind.OpenCode => "OpenCode",
            UsageProviderKind.Antigravity => "Antigravity",
            _ => "Claude"
        };

        LblTrayAutoHelp.Text = Loc.CurrentLang switch
        {
            "ko" => $"자동 모드: 현재 '{providerName}' 표시 중",
            "zh" => $"自动模式：正在显示 '{providerName}'",
            "ja" => $"自動モード：'{providerName}' を表示中",
            _ => $"Auto mode: Showing '{providerName}'"
        };
        LblTrayAutoHelp.Visibility = Visibility.Visible;
    }

    public void ShowNearTray()
    {
        AnchorToTrayCorner();
        Show();
        Activate();
        // 첫 레이아웃 패스 후 ActualHeight 가 안정될 때 한 번 더 정렬 (showing 시점엔 부정확할 수 있음)
        Dispatcher.InvokeAsync(AnchorToTrayCorner,
            System.Windows.Threading.DispatcherPriority.Render);
    }

    /// <summary>
    /// 저장됨 인디케이터 ✓ 를 페이드인 → 1초 유지 → 페이드아웃 으로 잠깐 보여준다.
    /// 동일한 시점에 여러 변경이 발생해도 부드럽게 다시 트리거되도록 단일 애니메이션을 갱신한다.
    /// </summary>
    private void FlashSavedIndicator()
    {
        if (LblSavedIndicator == null) return;

        // 진행 중이던 애니메이션이 있다면 즉시 1로 고정시킨 뒤 새 사이클 시작
        LblSavedIndicator.BeginAnimation(System.Windows.UIElement.OpacityProperty, null);
        LblSavedIndicator.Opacity = 0;

        var fadeIn = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = new Duration(TimeSpan.FromMilliseconds(150))
        };
        var fadeOut = new DoubleAnimation
        {
            From = 1,
            To = 0,
            BeginTime = TimeSpan.FromMilliseconds(900),
            Duration = new Duration(TimeSpan.FromMilliseconds(400))
        };
        var sb = new Storyboard();
        Storyboard.SetTarget(fadeIn, LblSavedIndicator);
        Storyboard.SetTargetProperty(fadeIn, new PropertyPath(System.Windows.UIElement.OpacityProperty));
        Storyboard.SetTarget(fadeOut, LblSavedIndicator);
        Storyboard.SetTargetProperty(fadeOut, new PropertyPath(System.Windows.UIElement.OpacityProperty));
        sb.Children.Add(fadeIn);
        sb.Children.Add(fadeOut);
        sb.Begin();
    }

    /// <summary>
    /// "Visible providers" 체크 상태에 따라 트레이 표시 기준 콤보의 해당 항목을 enable/disable.
    /// 켜져 있지 않은 공급자가 트레이 모드로 선택되어 있으면 자동으로 "자동" 으로 폴백.
    /// </summary>
    private void UpdateTrayModeAvailability()
    {
        if (TrayItemClaude   == null || TrayItemCodex     == null
         || TrayItemOpenCode == null || TrayItemAntigravity == null) return;

        TrayItemClaude.IsEnabled   = ChkVisibleClaude.IsChecked   == true;
        TrayItemCodex.IsEnabled    = ChkVisibleCodex.IsChecked    == true;
        TrayItemOpenCode.IsEnabled = ChkVisibleOpenCode.IsChecked == true;
        TrayItemAntigravity.IsEnabled = ChkVisibleAntigravity.IsChecked == true;

        // 현재 선택된 모드가 disable 상태가 되면 자동(Auto) 으로 폴백
        if (CmbTrayDisplayMode.SelectedItem is ComboBoxItem item &&
            item.IsEnabled == false)
        {
            CmbTrayDisplayMode.SelectedItem = TrayItemAuto;
        }
    }

    private void BtnProjectPage_Click(object sender, RoutedEventArgs e)
    {
        const string ProjectUrl = "https://jeiel85.github.io/claude-usage-tray-windows/";
        Process.Start(new ProcessStartInfo(ProjectUrl) { UseShellExecute = true });
    }

    private void BtnResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        // 안전한 기본값으로 일괄 복원 — 토픽 같은 사용자 입력값은 보존
        var preservedNtfyTopic = _vm.NtfyTopic;

        _isLoadingValues = true;
        try
        {
            // ViewModel 기본값 (NotificationSettings 의 디폴트와 정렬)
            _vm.NotificationsEnabled  = false;
            _vm.NotifyRateLimit       = true;
            _vm.NotifyOnQuotaReset    = false;
            _vm.Threshold50           = false;
            _vm.Threshold75           = true;
            _vm.Threshold90           = true;
            _vm.Threshold100          = true;
            _vm.PollingIntervalMinutes = 2;
            _vm.TrayDisplayMode       = UsageProviderKind.Auto;
            _vm.HideInactiveProviders = true;
            _vm.IsClaudeEnabled       = true;
            _vm.IsCodexEnabled        = true;
            _vm.IsOpenCodeEnabled     = true;
            _vm.IsAntigravityEnabled  = true;
            _vm.KeepPopupAboveTaskbar = false;
            _vm.UsagePanelOpacity     = 0.94;
            _vm.NtfySendFromThisPc    = true;
            _vm.NtfyTopic             = preservedNtfyTopic; // 사용자 토픽 보존
            _vm.UsageSyncEnabled      = false;
            _vm.UsageSyncFolderPath   = "";
            _vm.MobileEnabled         = false;
            _vm.MobileLan             = true;
            _vm.MobileTailscale       = true;
            _vm.MobileCloudflare      = false;
            _vm.AutoUpdateEnabled     = true;
            _vm.AutoUpdateCountdownSeconds = AppConstants.DefaultAutoUpdateCountdownSeconds;

            // UI 동기화
            ChkEnabled.IsChecked        = _vm.NotificationsEnabled;
            ChkRateLimit.IsChecked      = _vm.NotifyRateLimit;
            ChkQuotaReset.IsChecked     = _vm.NotifyOnQuotaReset;
            Chk50.IsChecked             = _vm.Threshold50;
            Chk75.IsChecked             = _vm.Threshold75;
            Chk90.IsChecked             = _vm.Threshold90;
            Chk100.IsChecked            = _vm.Threshold100;
            SliderPolling.Value         = _vm.PollingIntervalMinutes;
            UpdatePollingLabel(_vm.PollingIntervalMinutes);
            ChkHideInactive.IsChecked   = _vm.HideInactiveProviders;
            ChkVisibleClaude.IsChecked  = _vm.IsClaudeEnabled;
            ChkVisibleCodex.IsChecked   = _vm.IsCodexEnabled;
            ChkVisibleOpenCode.IsChecked= _vm.IsOpenCodeEnabled;
            ChkVisibleAntigravity.IsChecked = _vm.IsAntigravityEnabled;
            ChkKeepPopupAboveTaskbar.IsChecked = _vm.KeepPopupAboveTaskbar;
            SliderUsagePanelOpacity.Value = _vm.UsagePanelOpacity;
            ChkNtfySendFromThisPc.IsChecked = _vm.NtfySendFromThisPc;
            ChkUsageSyncEnabled.IsChecked = _vm.UsageSyncEnabled;
            TxtUsageSyncFolder.Text       = _vm.UsageSyncFolderPath;
            ChkMobileEnabled.IsChecked    = _vm.MobileEnabled;
            ChkMobileLan.IsChecked        = _vm.MobileLan;
            ChkMobileTailscale.IsChecked  = _vm.MobileTailscale;
            ChkMobileCloudflare.IsChecked = _vm.MobileCloudflare;
            UpdateMobileStatusLabel();
            ChkAutoUpdateEnabled.IsChecked  = _vm.AutoUpdateEnabled;
            SliderAutoUpdateCountdown.Value = _vm.AutoUpdateCountdownSeconds;
            UpdateAutoUpdateCountdownLabel(_vm.AutoUpdateCountdownSeconds);
            CmbTrayDisplayMode.SelectedItem = TrayItemAuto;

            UpdateUsageSyncStatusLabel();
            UpdateTrayModeAvailability();
            UpdateTrayAutoHelp();
        }
        finally
        {
            _isLoadingValues = false;
        }

        _vm.SaveSettingsCommand.Execute(null);
        FlashSavedIndicator();
        _ = _vm.RefreshAsync();
    }

    private void SliderUsagePanelOpacity_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingValues) return;

        _vm.UsagePanelOpacity = Math.Clamp(e.NewValue, 0.5, 1.0);
        ScheduleSliderSave();
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private async void BtnWeatherSearch_Click(object sender, RoutedEventArgs e)
    {
        var query = TxtWeatherSearch.Text.Trim();
        if (query.Length < 2) return;

        BtnWeatherSearch.IsEnabled = false;
        BtnWeatherSearch.Content = "...";

        try
        {
            var weatherService = new WeatherService();
            var results = await weatherService.SearchLocationsAsync(query, Loc.CurrentLang);

            CmbWeatherResults.Items.Clear();
            foreach (var r in results)
            {
                var label = $"{r.Name}, {r.Admin1 ?? ""}, {r.CountryCode}".TrimEnd(',', ' ');
                CmbWeatherResults.Items.Add(new ComboBoxItem
                {
                    Content = label,
                    Tag = r
                });
            }

            if (CmbWeatherResults.Items.Count == 0)
            {
                CmbWeatherResults.Visibility = Visibility.Collapsed;
                LblWeatherSearchError.Text = Loc.WeatherSearchNoResults;
                LblWeatherSearchError.Visibility = Visibility.Visible;
            }
            else
            {
                CmbWeatherResults.Visibility = Visibility.Visible;
                LblWeatherSearchError.Visibility = Visibility.Collapsed;
                CmbWeatherResults.IsDropDownOpen = true;
            }
        }
        catch
        {
            LblWeatherSearchError.Text = Loc.WeatherSearchFailed;
            LblWeatherSearchError.Visibility = Visibility.Visible;
        }
        finally
        {
            BtnWeatherSearch.IsEnabled = true;
            BtnWeatherSearch.Content = Loc.WeatherSearch;
        }
    }

    /// <summary>
    /// 예보 소스/모델 목록을 채운다. 표시 문구가 언어에 따라 바뀌므로 ApplyLocalization 에서
    /// 다시 호출되며, 그때 선택이 풀리지 않도록 현재 설정값으로 되돌려 놓는다.
    /// </summary>
    private void PopulateWeatherSourceCombos()
    {
        var wasLoading = _isLoadingValues;
        _isLoadingValues = true;

        try
        {
            CmbWeatherForecastSource.Items.Clear();
            foreach (var id in WeatherService.SelectableSources)
                CmbWeatherForecastSource.Items.Add(new ComboBoxItem
                {
                    Content = Loc.WeatherForecastSourceName(id),
                    Tag = id
                });

            CmbWeatherForecastModel.Items.Clear();
            foreach (var id in OpenMeteoForecastProvider.SelectableModels)
                CmbWeatherForecastModel.Items.Add(new ComboBoxItem
                {
                    Content = Loc.WeatherForecastModelName(id),
                    Tag = id
                });

            SelectComboByTag(CmbWeatherForecastSource, _vm.WeatherForecastSource);
            SelectComboByTag(CmbWeatherForecastModel, _vm.WeatherForecastModel);
            UpdateWeatherModelAvailability();
        }
        finally
        {
            _isLoadingValues = wasLoading;
        }
    }

    private static void SelectComboByTag(System.Windows.Controls.ComboBox combo, string tag)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboBoxItem item
                && string.Equals(item.Tag as string, tag, StringComparison.Ordinal))
            {
                combo.SelectedIndex = i;
                return;
            }
        }

        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    private static string? SelectedTag(System.Windows.Controls.ComboBox combo) =>
        (combo.SelectedItem as ComboBoxItem)?.Tag as string;

    /// <summary>모델 선택은 Open-Meteo 에만 있는 개념이라 다른 소스를 고르면 잠근다.</summary>
    private void UpdateWeatherModelAvailability()
    {
        var source = SelectedTag(CmbWeatherForecastSource) ?? WeatherService.AutoSource;
        CmbWeatherForecastModel.IsEnabled =
            source is WeatherService.AutoSource or OpenMeteoForecastProvider.ProviderId;
    }

    private void WeatherForecastSource_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateWeatherModelAvailability();

        if (_isLoadingValues) return;
        if (SelectedTag(CmbWeatherForecastSource) is not string source) return;

        _vm.WeatherForecastSource = source;
        _vm.SaveSettings();
    }

    private void WeatherForecastModel_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingValues) return;
        if (SelectedTag(CmbWeatherForecastModel) is not string model) return;

        _vm.WeatherForecastModel = model;
        _vm.SaveSettings();
    }

    private void WeatherSearch_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            BtnWeatherSearch_Click(sender, e);
            e.Handled = true;
        }
    }

    private async void BtnWeatherUseCurrentLocation_Click(object sender, RoutedEventArgs e)
    {
        BtnWeatherUseCurrentLocation.IsEnabled = false;
        var original = BtnWeatherUseCurrentLocation.Content;
        BtnWeatherUseCurrentLocation.Content = "···";

        try
        {
            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
            {
                LblWeatherSearchError.Text = Loc.WeatherSearchFailed;
                LblWeatherSearchError.Visibility = Visibility.Visible;
                return;
            }

            var geolocator = new Geolocator { DesiredAccuracy = PositionAccuracy.Default };
            var pos = await geolocator.GetGeopositionAsync();

            var lat = pos.Coordinate.Point.Position.Latitude;
            var lon = pos.Coordinate.Point.Position.Longitude;

            var weatherService = new WeatherService();
            var name = await weatherService.ReverseGeocodeAsync(lat, lon, Loc.CurrentLang);

            _vm.WeatherLocationName  = name ?? $"{lat:F4}, {lon:F4}";
            _vm.WeatherCountryCode   = "";
            _vm.WeatherLatitude      = lat;
            _vm.WeatherLongitude     = lon;
            _vm.WeatherTimezone      = "auto";
            _vm.WeatherLocationMode  = "windows";
            UpdateWeatherLocationLabel();
            _vm.SaveSettingsCommand.Execute(null);
            FlashSavedIndicator();
        }
        catch (Exception ex)
        {
            LblWeatherSearchError.Text = $"{Loc.WeatherSearchFailed}: {ex.Message}";
            LblWeatherSearchError.Visibility = Visibility.Visible;
        }
        finally
        {
            BtnWeatherUseCurrentLocation.IsEnabled = true;
            BtnWeatherUseCurrentLocation.Content = original;
        }
    }

    private void CmbWeatherResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingValues) return;
        if (CmbWeatherResults.SelectedItem is ComboBoxItem item && item.Tag is Models.WeatherLocation loc)
        {
            _vm.WeatherLocationName    = loc.Name;
            _vm.WeatherCountryCode     = loc.CountryCode;
            _vm.WeatherLatitude        = loc.Latitude;
            _vm.WeatherLongitude       = loc.Longitude;
            _vm.WeatherTimezone        = loc.Timezone;
            _vm.WeatherLocationMode    = "manual";
            UpdateWeatherLocationLabel();
            _vm.SaveSettingsCommand.Execute(null);
            FlashSavedIndicator();
            CmbWeatherResults.Visibility = Visibility.Collapsed;
        }
    }

    private void WeatherDailyTime_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_isLoadingValues) return;
        var text = TxtWeatherDailyTime.Text.Trim();
        if (System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d{2}:\d{2}$"))
        {
            _vm.WeatherDailyForecastTime = text;
            _vm.SaveSettingsCommand.Execute(null);
        }
    }

    private void WeatherThreshold_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_isLoadingValues) return;

        if (sender == TxtWeatherRainThreshold && int.TryParse(TxtWeatherRainThreshold.Text, out var rain))
        {
            _vm.WeatherRainProbabilityThreshold = Math.Clamp(rain, 0, 100);
            TxtWeatherRainThreshold.Text = _vm.WeatherRainProbabilityThreshold.ToString();
        }
        // NaN·∞(예: "NaN", "1e999")는 받지 않고 칸을 지금 값으로 되돌린다 — JSON 으로 저장할 수 없는 값이다(#334 리뷰).
        else if (sender == TxtWeatherHeatThreshold)
        {
            if (TryParseFinite(TxtWeatherHeatThreshold.Text, out var heat)) _vm.WeatherHighTemperatureThresholdC = heat;
            TxtWeatherHeatThreshold.Text = _vm.WeatherHighTemperatureThresholdC.ToString();
        }
        else if (sender == TxtWeatherColdThreshold)
        {
            if (TryParseFinite(TxtWeatherColdThreshold.Text, out var cold)) _vm.WeatherLowTemperatureThresholdC = cold;
            TxtWeatherColdThreshold.Text = _vm.WeatherLowTemperatureThresholdC.ToString();
        }
        else if (sender == TxtWeatherWindThreshold)
        {
            if (TryParseFinite(TxtWeatherWindThreshold.Text, out var wind)) _vm.WeatherWindSpeedThresholdKmh = Math.Max(0, wind);
            TxtWeatherWindThreshold.Text = _vm.WeatherWindSpeedThresholdKmh.ToString();
        }
        _vm.SaveSettingsCommand.Execute(null);
    }

    internal static bool TryParseFinite(string text, out double value) =>
        double.TryParse(text, out value) && double.IsFinite(value);

    private void UpdateWeatherLocationLabel()
    {
        if (!string.IsNullOrEmpty(_vm.WeatherLocationName))
        {
            var parts = new List<string> { _vm.WeatherLocationName };
            if (!string.IsNullOrEmpty(_vm.WeatherCountryCode))
                parts.Add(_vm.WeatherCountryCode.ToUpperInvariant());
            LblWeatherLocationSelected.Text = $"📍 {string.Join(", ", parts)}";
            LblWeatherLocationSelected.Visibility = Visibility.Visible;
        }
        else
        {
            LblWeatherLocationSelected.Visibility = Visibility.Collapsed;
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            FlushPendingSliderSave();
            Loc.LanguageChanged -= OnLanguageChanged;
            _vm.PropertyChanged -= OnVmPropertyChanged;
            _vm.Mobile.Changed -= OnMobileChanged;
        }

        _disposed = true;
    }
}
