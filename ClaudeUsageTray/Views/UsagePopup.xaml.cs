using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;

namespace ClaudeUsageTray.Views;

public partial class UsagePopup : Window, IDisposable
{
    /// <summary>
    /// 창 사각형과 작업 영역 가장자리 사이 간격 (DIP). 트레이 모서리 기본 위치와 자석이 함께 쓴다 —
    /// 오른쪽 아래에 붙이면 기본 위치와 같아진다 (#216). 기본 화면은 이 안쪽에 그림자 여백 8 이 더 있다.
    /// </summary>
    private const double EdgeGap = 8;

    private readonly MainViewModel _vm;
    private readonly WindowEdgeSnapper _edgeSnapper;
    private SettingsWindow? _settingsWindow;
    private bool _showHourly = false;
    private bool _settingsOpen = false;
    private bool _disposed = false;

    /// <summary>
    /// 이번에 연 뒤 사용자가 창을 끌어 옮겼는지. 옮기지 않았으면 크기가 바뀔 때 트레이 모서리에 다시 맞추고,
    /// 옮겼으면 그 자리(붙인 가장자리)를 지킨다. ShowNearTray 가 트레이 모서리로 되돌리며 지운다.
    /// </summary>
    private bool _userMoved = false;

    public UsagePopup(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;

        // 끄는 동안 작업 영역 가장자리에 자석처럼 붙인다 (#214). 기본 위치와 같은 간격을 두고 붙는다 (#216).
        _edgeSnapper = new WindowEdgeSnapper(this, EdgeGap);

        Deactivated += (_, _) => { if (!_settingsOpen && !_loginWindowOpen && !_vm.KeepPopupAboveTaskbar) Hide(); };
        MouseLeftButtonDown += (_, e) =>
        {
            if (e.Handled) return;

            var startLeft = Left;
            var startTop = Top;
            try
            {
                DragMove();
            }
            finally
            {
                if (Left != startLeft || Top != startTop)
                {
                    _userMoved = true;
                    ApplyMaxHeight();
                    _edgeSnapper.KeepInWorkArea();
                }
            }
        };
        PreviewKeyDown += OnPreviewKeyDown;

        // v1.26.0: 컨텐츠 크기 변경(focus 토글) 시 우하단 앵커 자동 유지 — 작업표시줄 침범 방지
        SizeChanged += OnSizeChangedKeepAnchor;

        vm.PropertyChanged += OnVmPropertyChanged;
        Loaded += (_, _) =>
        {
            ApplyMaxHeight();
            ApplyPopupMode();
            RefreshChart();
        };
        UpdateToggleStyle();
    }

    /// <summary>
    /// popup 의 컨텐츠 사이즈가 변경되면(예: 사용자가 컴팩트 행 클릭 → 다른 공급자 detail 펼침)
    /// 우하단 모서리 앵커를 다시 적용해 작업표시줄 위로 끌어올린다.
    /// 사용자가 옮긴 창은 트레이 모서리로 되돌리지 않고, 붙어 있던 가장자리에 남긴 채 작업 영역 안에 둔다 (#214).
    /// </summary>
    private void OnSizeChangedKeepAnchor(object sender, SizeChangedEventArgs e)
    {
        if (!IsLoaded || !IsVisible) return;

        if (_userMoved)
            _edgeSnapper.KeepInWorkAreaAfterResize(e.PreviousSize, e.NewSize);
        else
            AnchorToTrayCorner();
    }

    /// <summary>
    /// popup 우하단(작업표시줄 위) <see cref="EdgeGap"/> 마진 위치로 정렬. 화면 work area 밖으로 밀려나지 않도록 클램프.
    /// </summary>
    private void AnchorToTrayCorner()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - EdgeGap;
        Top  = Math.Max(workArea.Top, workArea.Bottom - ActualHeight - EdgeGap);
    }

    /// <summary>
    /// popup 최대 높이를 현재 작업영역 높이로 클램프 — 극단적으로 작은 모니터/공급자 4개 활성 케이스 안전망.
    /// 사용자가 다른 모니터로 옮긴 창은 그 모니터의 작업 영역을 쓴다 (#214).
    /// </summary>
    private void ApplyMaxHeight()
    {
        var workAreaHeight = (_userMoved ? _edgeSnapper.CurrentWorkAreaHeight() : null)
                             ?? SystemParameters.WorkArea.Height;
        MaxHeight = workAreaHeight - 24;
    }

    private void ApplyPopupMode()
    {
        Opacity = _vm.KeepPopupAboveTaskbar ? _vm.UsagePanelOpacity : 1.0;
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.HistoryData) or nameof(MainViewModel.HourlyTokens))
        {
            Dispatcher.Invoke(RefreshChart);
            return;
        }

        // 언어가 바뀌면 전체 갱신(빈 이름)이 온다 — 코드에서 넣은 차트 제목·전환 글자도 다시 쓴다.
        if (string.IsNullOrEmpty(e.PropertyName))
        {
            Dispatcher.Invoke(() =>
            {
                UpdateToggleStyle();
                RefreshChart();
            });
            return;
        }

        if (e.PropertyName is nameof(MainViewModel.KeepPopupAboveTaskbar) or nameof(MainViewModel.UsagePanelOpacity))
            Dispatcher.Invoke(ApplyPopupMode);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            _vm.PropertyChanged -= OnVmPropertyChanged;
            _edgeSnapper.Dispose();
            _settingsWindow?.Dispose();
        }

        _disposed = true;
    }

    private void Toggle7DayBtn_Click(object sender, RoutedEventArgs e)
    {
        _showHourly = false;
        UpdateToggleStyle();
        RefreshChart();
    }

    private void ToggleHourlyBtn_Click(object sender, RoutedEventArgs e)
    {
        _showHourly = true;
        UpdateToggleStyle();
        RefreshChart();
    }

    private void UpdateToggleStyle()
    {
        Toggle7DayBtn.Content   = Loc.SevenDayToggle;
        ToggleHourlyBtn.Content = Loc.TodayToggle;
        Toggle7DayBtn.IsChecked   = !_showHourly;
        ToggleHourlyBtn.IsChecked = _showHourly;

        ChartTitleLabel.Text = _showHourly
            ? Services.Loc.HourlyChartTitle
            : Services.Loc.HistoryTitle;
    }

    private void RefreshChart()
    {
        // 캔버스 폭이 잡히기 전에 그리면 막대가 카드 밖으로 나간다 — SizeChanged 가 올 때 다시 그린다.
        if (HistoryCanvas.ActualWidth < 10) return;

        UsageBars.Draw(HistoryCanvas, _showHourly ? HourlyBars() : DailyBars());
    }

    private void HistoryCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged) RefreshChart();
    }

    /// <summary>오늘 0시부터 지금까지 시간별 토큰. 이름표는 6시간마다와 지금 시각에만 단다.</summary>
    private IReadOnlyList<UsageBar> HourlyBars()
    {
        var data = _vm.HourlyTokens;
        if (data is null) return [];

        var now = DateTime.Now.Hour;
        return Enumerable.Range(0, now + 1)
            .Select(h => new UsageBar(
                Label: h == now || (h % 6 == 0 && now - h >= 2) ? $"{h}" : "",
                Tip: $"{h:00}:00 – {h:00}:59\n{data[h]:N0} {Loc.Tokens}",
                Value: data[h],
                IsCurrent: h == now))
            .ToList();
    }

    private IReadOnlyList<UsageBar> DailyBars()
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        return (_vm.HistoryData ?? [])
            .Select(s =>
            {
                var total = s.InputTokens + s.OutputTokens + s.CacheReadTokens + s.CacheWriteTokens;
                return new UsageBar(
                    Label: s.Date.Length >= 10 ? s.Date[5..] : s.Date,
                    Tip: $"{s.Date}\n{total:N0} {Loc.Tokens}",
                    Value: total,
                    IsCurrent: s.Date == today);
            })
            .ToList();
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        bool isEsc   = e.Key == Key.Escape;
        bool isCtrlW = e.Key == Key.W && (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        bool isAltF4 = e.Key == Key.F4 && (Keyboard.Modifiers & ModifierKeys.Alt) != 0;

        if (isEsc || isCtrlW || isAltF4)
        {
            Hide();
            e.Handled = true;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Alt+F4 또는 시스템 닫기 → 실제 종료 대신 숨김 처리
        e.Cancel = true;
        Hide();
    }

    protected override void OnSourceInitialized(EventArgs e) => base.OnSourceInitialized(e);

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn) btn.IsEnabled = false;
        await _vm.RefreshNowAsync();
        if (sender is System.Windows.Controls.Button b) b.IsEnabled = true;
    }

    private void SettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        ToggleSettingsWindow();
    }

    public void ShowSettingsWindow()
    {
        EnsureSettingsWindow();
        _settingsOpen = true;
        _settingsWindow!.ShowNearTray();
    }

    private void ToggleSettingsWindow()
    {
        EnsureSettingsWindow();

        if (_settingsWindow!.IsVisible)
        {
            _settingsOpen = false;
            _settingsWindow.Hide();
        }
        else
        {
            _settingsOpen = true;
            _settingsWindow.ShowNearTray();
        }
    }

    private void EnsureSettingsWindow()
    {
        if (_settingsWindow != null)
            return;

        _settingsWindow = new SettingsWindow(_vm);
        _settingsWindow.IsVisibleChanged += (_, ev) =>
        {
            if (!(bool)ev.NewValue)
            {
                _settingsOpen = false;
                // 사용자가 옮겨 둔 창은 그 자리에 둔다 — 트레이 모서리로 되돌리면 붙여 둔 가장자리를 잃는다 (#214)
                if (_userMoved && IsVisible)
                    Activate();
                else
                    ShowNearTray();
            }
        };
    }

    private void QuitBtn_Click(object sender, RoutedEventArgs e) =>
        System.Windows.Application.Current.Shutdown();

    // ===== Agent focus 전환 핸들러 (v1.25.0 신규) =====
    // 클릭 시 해당 공급자만 상세 펼치고 나머지는 컴팩트 행으로 접힘. 영속화 자동.
    private void ClaudeFocus_Click(object sender, RoutedEventArgs e)   => SetFocusedProvider(Models.UsageProviderKind.Claude);
    private void CodexFocus_Click(object sender, RoutedEventArgs e)    => SetFocusedProvider(Models.UsageProviderKind.Codex);
    private void OpenCodeFocus_Click(object sender, RoutedEventArgs e) => SetFocusedProvider(Models.UsageProviderKind.OpenCode);
    private async void OpenCodeWebLogin_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.OpenCodeVm.IsWebLoginRunning) return;
        if (await WithLoginWindowAsync(_vm.OpenCodeVm.ConnectWebUsageAsync))
            await _vm.RefreshAsync();
    }
    private bool _consoleReconnectRunning;
    private async void ConsoleCreditsReconnect_Click(object sender, RoutedEventArgs e)
    {
        if (_consoleReconnectRunning) return;
        _consoleReconnectRunning = true;
        try
        {
            // 실패·취소 이유를 줄에 보인다(#356) — 성공하면 null 이라 지운다.
            _vm.ClaudeVm.ConsoleReconnectError = await WithLoginWindowAsync(_vm.ConnectConsoleCreditsAsync) ?? "";
        }
        finally
        {
            _consoleReconnectRunning = false;
        }
    }

    /// <summary>Console 크레딧 줄 → API 키별 이번 달 비용 창(#382). 창이 떠 있는 동안 팝업은 숨지 않는다.</summary>
    private void ConsoleCreditsRow_Click(object sender, MouseButtonEventArgs e)
    {
        if (_loginWindowOpen || !_vm.IsConsoleCreditsConnected) return;
        e.Handled = true;
        _loginWindowOpen = true;
        try
        {
            ConsoleKeyCostWindow.ShowNextTo(this, _vm.GetConsoleKeyCostsAsync);
        }
        finally
        {
            _loginWindowOpen = false;
            if (IsVisible) Activate();
        }
    }

    // 로그인 창(Console·OpenCode 웹 세션)이 떠 있는 동안 — 그 창이 앞으로 오며 팝업이 비활성돼도 숨지 않는다(#356).
    private bool _loginWindowOpen;

    /// <summary>
    /// 팝업에서 로그인 창을 여는 동안 팝업을 숨기지 않고(예전에는 로그인 창이 앞으로 오는 순간 비활성으로 닫혀 결과를 바로 못 봤다),
    /// 맨 위 고정을 잠시 풀어 로그인 창을 가리지 않게 한다. 끝나면 되돌리고 팝업을 다시 앞으로 — 설정 창의 Console 연결과 같은 방식.
    /// </summary>
    private async Task<T> WithLoginWindowAsync<T>(Func<Task<T>> login)
    {
        var wasTopmost = Topmost;
        _loginWindowOpen = true;
        Topmost = false;
        try
        {
            return await login();
        }
        finally
        {
            _loginWindowOpen = false;
            Topmost = wasTopmost;
            if (IsVisible) Activate();
        }
    }
    private void AntigravityFocus_Click(object sender, RoutedEventArgs e) => SetFocusedProvider(Models.UsageProviderKind.Antigravity);
    /// <summary>펼친 카드의 접기 버튼 — 목록만 남긴다.</summary>
    private void Collapse_Click(object sender, RoutedEventArgs e) => SetFocusedProvider(_vm.FocusedProvider);
    private void HmsFocus_Click(object sender, RoutedEventArgs e) => SetFocusedProvider(MainViewModel.HmsFocusKey);

    private void SetFocusedProvider(string provider)
    {
        // 같은 공급자 클릭 → 토글 off (모두 접기)
        if (_vm.FocusedProvider == provider)
        {
            _vm.FocusedProvider = "";
            _vm.SaveSettingsCommand.Execute(null);
            return;
        }
        _vm.FocusedProvider = provider;
        _vm.SaveSettingsCommand.Execute(null);
    }

    public void ShowNearTray()
    {
        _userMoved = false;
        ApplyMaxHeight();
        ApplyPopupMode();

        // 작은 화면(work area 높이 ≤ 800px)에서는 Claude 상세를 펼치면 팝업이 찌그러지므로
        // 모든 섹션을 접은 상태로 연다. 사용자가 원하는 공급자를 직접 클릭하여 펼칠 수 있다.
        if (SystemParameters.WorkArea.Height <= 800)
        {
            _vm.FocusedProvider = "";
        }

        AnchorToTrayCorner();
        Show();
        Activate();
        // 첫 레이아웃 패스 후 ActualHeight 가 안정될 때 한 번 더 정렬 (showing 시점엔 부정확할 수 있음)
        Dispatcher.InvokeAsync(AnchorToTrayCorner,
            System.Windows.Threading.DispatcherPriority.Render);
    }
}
