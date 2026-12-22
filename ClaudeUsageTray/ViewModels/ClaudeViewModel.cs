using CommunityToolkit.Mvvm.ComponentModel;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;

namespace ClaudeUsageTray.ViewModels;

// Claude 섹션의 표시 상태 홀더. 값은 전적으로 MainViewModel.RefreshClaudeAsync 가 채우고
// UsagePopup.xaml 이 바인딩한다. (자체 새로고침 로직은 MainViewModel 로 일원화되어 제거됨)
public partial class ClaudeViewModel : ObservableObject
{
    [ObservableProperty][NotifyPropertyChangedFor(nameof(ShortPercentLabel))] private double _shortPercent = 0;
    [ObservableProperty] private string _shortReset = "";
    [ObservableProperty][NotifyPropertyChangedFor(nameof(LongPercentLabel))] private double _longPercent = 0;
    [ObservableProperty] private string _longReset = "";

    // 할당량을 한 번이라도 받아왔는지. false 면 ShortPercent/LongPercent 의 0 은 "사용 0%"가 아니라
    // "아직 모름"이므로, 0% 라고 단정해 보여주지 않는다.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortPercentLabel))]
    [NotifyPropertyChangedFor(nameof(LongPercentLabel))]
    private bool _hasQuotaData = false;

    public string ShortPercentLabel => HasQuotaData ? ShortPercent.ToString("P0") : Loc.QuotaUnknownMark;
    public string LongPercentLabel  => HasQuotaData ? LongPercent.ToString("P0")  : Loc.QuotaUnknownMark;

    // 시간 진행률(윈도우 경과 비율, 0~1) — 사용량 막대와 비교해 페이스를 육안으로 드러낸다.
    // *UsageCapped = min(사용량, 시간) — 보라 레이어 폭. 사용량이 시간을 앞지른 만큼만 주황으로 노출된다.
    // Has*Timeline 이 false 면 지금이 창 밖이라 위치를 모른다는 뜻 — 마커를 아예 숨긴다.
    [ObservableProperty] private double _shortTimePercent = 0;
    [ObservableProperty] private bool _hasShortTimeline = false;
    [ObservableProperty] private double _shortUsageCapped = 0;
    [ObservableProperty] private double _longTimePercent = 0;
    [ObservableProperty] private bool _hasLongTimeline = false;
    [ObservableProperty] private double _longUsageCapped = 0;
    [ObservableProperty] private string _shortPaceTip = "";
    [ObservableProperty] private string _longPaceTip = "";
    [ObservableProperty] private string _shortSummary = "";
    [ObservableProperty] private string _longSummary = "";
    [ObservableProperty] private string _shortDepletion = "";
    [ObservableProperty] private string _longDepletion = "";

    // 특정 모델에만 걸린 한도(Sonnet·Fable 등, #187) — 7일 게이지 아래에 창마다 한 줄.
    // 행 이름은 만들 때 정해지므로, 언어가 바뀌거나 리셋이 지나면 이 원본으로 다시 만든다.
    [ObservableProperty] private IReadOnlyList<QuotaGaugeRow> _modelLimits = [];
    private IReadOnlyList<AdditionalQuotaWindow> _modelLimitSource = [];

    internal void SetModelLimits(IReadOnlyList<AdditionalQuotaWindow> windows, DateTimeOffset now, bool showAbsoluteResetTime)
    {
        _modelLimitSource = windows;
        ModelLimits = BuildModelLimitRows(windows, now, showAbsoluteResetTime);
    }

    internal void RebuildModelLimits(DateTimeOffset now, bool showAbsoluteResetTime) =>
        SetModelLimits(_modelLimitSource, now, showAbsoluteResetTime);

    /// <summary>매초 호출 — 리셋이 지난 창은 다음 조회를 기다리지 않고 바로 뺀다(리셋 전 사용률이 남아 보이지 않게).</summary>
    internal void UpdateModelLimitTimeProgress(DateTimeOffset now, bool showAbsoluteResetTime)
    {
        if (ModelLimits.Any(row => UsageCalculator.IsWindowEnded(row.ResetAt, now)))
        {
            RebuildModelLimits(now, showAbsoluteResetTime);
            return;
        }

        foreach (var row in ModelLimits)
            row.UpdateTimeProgress(now, showAbsoluteResetTime);
    }

    /// <summary>
    /// 행 이름은 서버가 준 모델 표시 이름 그대로 — "Fable · 주간". 이름이 비어 있으면(손으로 고친 동기화 파일 등)
    /// " · 주간" 같은 빈 이름 대신 한도 ID 로 부른다.
    /// </summary>
    internal static IReadOnlyList<QuotaGaugeRow> BuildModelLimitRows(
        IEnumerable<AdditionalQuotaWindow> windows, DateTimeOffset now, bool showAbsoluteResetTime) =>
        QuotaGaugeRow.BuildRows(windows,
            window => string.IsNullOrWhiteSpace(window.LimitName) ? window.LimitId : window.LimitName,
            now, showAbsoluteResetTime);
    [ObservableProperty][NotifyPropertyChangedFor(nameof(ShowLoginAction))] private bool _hasError = false;
    [ObservableProperty] private string _errorMessage = "";

    // 재로그인만이 해결책인 에러(refresh 토큰 거절·토큰 없음)인지 — 팝업에 "터미널에서 로그인" 버튼을 띄운다(#180).
    // HasError 와 함께 봐서, 에러를 지우는 경로가 이 값을 따로 내리지 않아도 버튼이 남지 않게 한다.
    [ObservableProperty][NotifyPropertyChangedFor(nameof(ShowLoginAction))] private bool _needsLogin = false;
    [ObservableProperty] private string _loginLaunchError = "";
    public bool ShowLoginAction => HasError && NeedsLogin;

    // claude CLI 가 이 PC 에 있는지 — 없으면 버튼이 "설치 후 로그인" 으로 바뀌어, 누르기 전에 설치가 진행된다는 걸 알린다.
    // 실제 분기는 클릭 시점에 다시 찾으므로 이 값은 문구용 힌트다. 모르는 동안은 설치돼 있다고 본다.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LoginActionLabel))]
    [NotifyPropertyChangedFor(nameof(LoginActionTooltip))]
    private bool _isCliInstalled = true;

    public string LoginActionLabel   => IsCliInstalled ? Loc.ClaudeLoginInTerminal : Loc.ClaudeInstallAndLogin;
    public string LoginActionTooltip => IsCliInstalled ? Loc.ClaudeLoginInTerminalTooltip : Loc.ClaudeInstallAndLoginTooltip;

    public void RefreshLocalizedLabels()
    {
        OnPropertyChanged(nameof(LoginActionLabel));
        OnPropertyChanged(nameof(LoginActionTooltip));
        OnPropertyChanged(nameof(ShortPercentLabel));
        OnPropertyChanged(nameof(LongPercentLabel));
        OnPropertyChanged(nameof(HistoryChartTitle));
        RefreshConsoleCredits();
    }

    // 에러가 풀리면 지난 실행 실패 문구도 함께 지운다 — 다음에 다시 로그인이 필요해질 때 옛 실패가 보이지 않게.
    partial void OnHasErrorChanged(bool value)
    {
        if (!value) LoginLaunchError = "";
    }
    [ObservableProperty] private string _apiNote = "";
    [ObservableProperty] private long _todayInputTokens = 0;
    [ObservableProperty] private long _todayOutputTokens = 0;
    [ObservableProperty] private long _todayCacheRead = 0;
    [ObservableProperty] private long _todayCacheWrite = 0;
    [ObservableProperty] private string _sessionsLabel = "";
    [ObservableProperty] private bool _hasRateLimitHit = false;
    [ObservableProperty] private string _rateLimitInfo = "";
    [ObservableProperty] private bool _extraUsageEnabled = false;
    // 추가 사용 줄을 보일지 — 켜져 있거나, 켠 적 있는 계정이 꺼진 이유를 보여야 할 때(#351).
    [ObservableProperty] private bool _extraUsageVisible = false;
    [ObservableProperty] private bool _extraHasLimit = false;
    [ObservableProperty] private double _extraUsagePercent = 0;
    [ObservableProperty] private string _extraCreditsLabel = "";
    [ObservableProperty] private bool _isExtraOnlyMode = false;

    // Console 프로모션 크레딧(#354) — claude.ai 추가 사용과 다른 돈이라 줄을 따로 둔다. 연결하지 않은 PC 에는 아무것도 없다.
    [ObservableProperty] private bool _consoleCreditsVisible = false;
    [ObservableProperty] private double _consoleCreditsPercent = 0;
    [ObservableProperty] private string _consoleCreditsLabel = "";
    [ObservableProperty] private bool _consoleNeedsReconnect = false;
    // 팝업 '다시 연결' 이 실패·취소된 이유(#356). 새 조회 결과가 오면(다시 연결 성공·로그아웃 상태 변화) 지운다.
    [ObservableProperty] private string _consoleReconnectError = "";
    // 시간선(#359) — 지급부터 만료까지 지난 비율. 지급 시각·만료일을 모르면 숨긴다.
    [ObservableProperty] private double _consoleCreditsTimePercent = 0;
    [ObservableProperty] private bool _hasConsoleCreditsTimeline = false;
    private ClaudeConsoleReadResult _consoleResult = ClaudeConsoleReadResult.NotConnected;

    /// <summary>
    /// 지금 줄에 보이는 Console 크레딧(#365) — 휴대폰 피드가 같은 값을 싣는다. 사용량 갱신은 백그라운드 스레드에서
    /// 읽으므로 결과 레코드 참조 하나만 읽는다(레코드는 바뀌지 않음).
    /// </summary>
    internal ClaudeConsoleCredits? CurrentConsoleCredits =>
        _consoleResult is { State: ClaudeConsoleSessionState.Ok, Credits: { } credits } ? credits : null;

    internal void ApplyConsoleCredits(ClaudeConsoleReadResult result)
    {
        // 일시 조회 실패(Unavailable)면 직전 Ok 값을 계속 보인다(#367) — 줄과 휴대폰 크레딧이 실패마다 사라졌다 나타나지 않게.
        // 서비스도 직전 Ok 를 돌려주지만(ClaudeConsoleCreditService.RegisterFailure) 그 캐시가 없는 경로(디스패처 없음 등)까지 여기서 지킨다.
        // 로그아웃(SignedOut)·연결 해제(NotConnected)는 그대로 반영한다.
        if (result.State == ClaudeConsoleSessionState.Unavailable && _consoleResult.State == ClaudeConsoleSessionState.Ok)
            return;
        if (result.State != _consoleResult.State || result.State == ClaudeConsoleSessionState.Ok) ConsoleReconnectError = "";
        _consoleResult = result;
        RefreshConsoleCredits();
    }

    /// <summary>마지막 조회 결과로 줄을 다시 그린다 — 언어가 바뀌면 문구만 새로 만든다.</summary>
    internal void RefreshConsoleCredits()
    {
        var credits = _consoleResult.State == ClaudeConsoleSessionState.Ok ? _consoleResult.Credits : null;
        ConsoleCreditsVisible = credits != null;
        ConsoleCreditsPercent = credits?.UsedFraction ?? 0;
        ConsoleCreditsLabel = credits != null ? ClaudeExtraUsageText.DescribeConsoleCredits(credits) : "";
        ConsoleNeedsReconnect = _consoleResult.State == ClaudeConsoleSessionState.SignedOut;
        UpdateConsoleCreditsTimeProgress(DateTimeOffset.Now);
    }

    /// <summary>매초 호출 — 다른 게이지의 시간선처럼 흐르게 한다.</summary>
    internal void UpdateConsoleCreditsTimeProgress(DateTimeOffset now)
    {
        var credits = _consoleResult.State == ClaudeConsoleSessionState.Ok ? _consoleResult.Credits : null;
        var progress = credits?.TimeProgress(now);
        HasConsoleCreditsTimeline = progress.HasValue;
        ConsoleCreditsTimePercent = progress ?? 0;
    }
    [ObservableProperty] private IReadOnlyList<DailyStats> _historyData = [];
    [ObservableProperty] private long[] _hourlyTokens = new long[24];
    [ObservableProperty] private string _todayCostLabel = "";
    [ObservableProperty] private bool _isActive = false;
    [ObservableProperty] private bool _isUsageEmpty = true;
    [ObservableProperty] private bool _isSubscribed = false;

    public string HistoryChartTitle => Loc.HistoryTitleFor("Claude");
}
