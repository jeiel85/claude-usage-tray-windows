using System.Diagnostics;
using System.Text.Json;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.Mobile;
using ClaudeUsageTray.Services.Forecasts;
using ClaudeUsageTray.Views;
using Timer = System.Timers.Timer;

namespace ClaudeUsageTray.ViewModels;

    public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly UsageApiService _api;
    private readonly CredentialService _credentials;
    private readonly ClaudeAccountProfileReader _claudeAccount;
    private readonly SessionMonitor _session;
    private readonly CodexUsageMonitor _codex;
    private readonly OpenCodeUsageMonitor _openCode;
    private readonly AntigravityUsageMonitor _antigravity;
    private readonly NotificationService _notifier;
    private readonly SettingsService _settingsService;
    private readonly UpdateService _updater;
    private readonly HistoryService _history;
    private readonly UsageSyncService _usageSync;
    /// <summary>마지막으로 성공한 Claude 할당량(#99) — 재시작 직후 API 가 막혀 있어도 이전 값을 보인다.</summary>
    private readonly LastClaudeQuotaCache _lastClaudeQuota;
    private readonly WeatherService _weather;
    private readonly WeatherAlertService _weatherAlert;
    private readonly ClaudeConsoleCreditService? _consoleCredits;
    private readonly Timer _timer;
    private readonly Timer _countdownTimer;
    private readonly Timer _updateTimer;
    /// <summary>주기 확인이 찾은 업데이트를 자리를 비웠을 때 제안하려고 1분마다 유휴 시간을 본다(#89). 제안할 것이 있을 때만 돈다.</summary>
    private readonly Timer _idleUpdateTimer;
    /// <summary>주기 확인이 새 버전을 찾아 아직 대화상자로 제안하지 않았는지. 대화상자가 한 번 열리면(어느 경로든) 내린다.</summary>
    private volatile bool _idleUpdateOfferArmed;
    private int _secondsUntilRefresh = 0;

    public AntigravityViewModel AntigravityVm { get; }
    public WeatherViewModel WeatherVm { get; }
    public OpenCodeViewModel OpenCodeVm { get; }
    /// <summary>100milionseek(DeepSeek 무료 API) 일일 한도 — OpenCode 와 별도 섹션(#311).</summary>
    public HmsViewModel HmsVm { get; }
    /// <summary>
    /// 펼침 상태 키. <see cref="UsageProviderKind"/> 가 아니다 — 트레이 표시 기준·공급자 표시 목록에는 넣지 않는
    /// 임시 섹션이라 펼침에만 쓴다.
    /// </summary>
    public const string HmsFocusKey = "hms";
    public CodexViewModel CodexVm { get; }
    public ClaudeViewModel ClaudeVm { get; }

    // Tracks previous 5h usage to detect threshold crossings
    private double _prevShortPercent = -1;
    private double _prevExtraPercent = -1;
    private bool _prevHadRateLimit = false;

    // Tracks early exhaustion detection per reset cycle
    private string _prevShortDepletion = "";
    private DateTimeOffset? _lastNotifiedEarlyDepletionAt;

    // Last known good API data (kept when rate-limited so UI doesn't reset to 0).
    // null = 아직 한 번도 조회에 성공하지 못함 — 이 상태를 0% 로 표시하면 "여유 100%"라는
    // 거짓 정보가 되므로 UI 에서 "—" 로 구분해야 한다.
    private double? _lastKnownShortPercent;
    private double? _lastKnownLongPercent;
    private string _lastKnownShortReset = "";
    private string _lastKnownLongReset = "";

    // Rate limit backoff — skip API calls until this time
    private DateTimeOffset _apiRetryAfter = DateTimeOffset.MinValue;
    private readonly ClaudeApiBlockLog _claudeBlockLog = new(DiagnosticLog.Write);
    // "터미널에서 로그인" 뒤 자격 파일 변경을 기다리는 감시(#180). 새로 누르거나 종료하면 취소한다.
    private CancellationTokenSource? _claudeLoginWatchCts;
    // 버튼 문구용 CLI 설치 확인이 진행 중인지(0/1) — 막힌 탐색이 새로고침마다 쌓이지 않게 한다.
    private int _claudeCliProbeRunning;
    private DateTimeOffset _weatherLastRefresh = DateTimeOffset.MinValue;

    [ObservableProperty] private string _statusText = "Loading...";
    [ObservableProperty] private string _nextRefreshLabel = "";
    [ObservableProperty] private bool _isLoading = true;
    [ObservableProperty] private string _lastUpdatedLabel = "";
    [ObservableProperty] private bool _hasError = false;
    [ObservableProperty] private string _errorMessage = "";

    // Claude usage → ClaudeVm (ShortPercent, LongPercent, HasError, etc.)

    // Codex Usage
    [ObservableProperty] private double _codexPercent = 0;
    [ObservableProperty] private string _codexReset = "";
    [ObservableProperty] private string _codexDataSource = "";
    [ObservableProperty] private bool _codexHasError = false;
    [ObservableProperty] private string _codexErrorMessage = "";
    // 이 PC 의 Codex 로그인이 서버에서 거부돼 로컬 로그로 표시 중인지(#198) — 다른 PC 값으로 게이지를 채워도 이 PC 사정이라 그대로 둔다.
    [ObservableProperty] private bool _codexNeedsSignIn;
    [ObservableProperty] private string _codexNote = Loc.ProviderCodexNote;
    [ObservableProperty] private string _codexSummary = "";
    // v1.26.0: 보조(secondary) 윈도우 — Anthropic 의 7d 와 같은 위치
    [ObservableProperty] private double _codexLongPercent = 0;
    [ObservableProperty] private string _codexLongReset = "";
    [ObservableProperty] private string _codexLongSummary = "";
    [ObservableProperty] private bool _isCodexLongVisible = false;   // secondary 응답이 있을 때만 노출
    [ObservableProperty] private double _codexShortTimePercent = 0;
    [ObservableProperty] private double _codexLongTimePercent = 0;
    // 시간선 표시 여부 — 지금이 창 밖(리셋이 이미 지났거나 창 길이가 어긋남)이면 마커를 숨긴다.
    [ObservableProperty] private bool _hasCodexShortTimeline = false;
    [ObservableProperty] private bool _hasCodexLongTimeline = false;
    [ObservableProperty] private string _codexShortPaceTip = "";
    [ObservableProperty] private string _codexLongPaceTip = "";
    // v1.26.0: PlanType 라벨 ("ChatGPT Plus"). 요금제를 모르면 비워 두고 배지를 숨긴다.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCodexPlanBadgeVisible))]
    private string _codexPlanLabel = "";
    // 지금 유료 ChatGPT 구독으로 로그인돼 있는지. 근거는 배지 문구도 세션 로그의 plan_type 도 아닌
    // CodexUsageMonitor.GetCurrentPlanType() 이다 — 로그의 plan_type 은 로그아웃 뒤에도 남기 때문이다.
    private bool _isCodexSubscribed;
    [ObservableProperty] private string _codexShortWindowLabel = Loc.ShortWindow;
    [ObservableProperty] private string _codexLongWindowLabel = Loc.LongWindow;
    // 오늘의 토큰 3타일 (Input / Output / CacheRead — Codex는 cache write 개념 없어 타일 자체를 두지 않음)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCodexTokenRowVisible))]
    private string _codexInputLabel = "—";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCodexTokenRowVisible))]
    private string _codexOutputLabel = "—";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCodexTokenRowVisible))]
    private string _codexCacheReadLabel = "—";
    // 기본 창 말고 따로 걸린 한도(이미지 생성 등, #182) — 창마다 한 줄.
    [ObservableProperty] private System.Collections.Generic.IReadOnlyList<QuotaGaugeRow> _codexAdditionalLimits =
        System.Array.Empty<QuotaGaugeRow>();
    // 행 이름은 만들 때 정해지므로, 언어가 바뀌면 이 원본으로 다시 만든다.
    private System.Collections.Generic.IReadOnlyList<AdditionalQuotaWindow> _codexAdditionalSource =
        System.Array.Empty<AdditionalQuotaWindow>();

    // OpenCode Usage
    [ObservableProperty] private bool _openCodeHasError = false;
    [ObservableProperty] private string _openCodeErrorMessage = "";
    [ObservableProperty] private string _openCodeNote = Loc.ProviderOpenCodeNote;
    [ObservableProperty] private string _openCodeSummary = "";
    [ObservableProperty] private string _openCodeInputLabel = "";
    [ObservableProperty] private string _openCodeOutputLabel = "";
    [ObservableProperty] private string _openCodeRequestCountLabel = "";
    // 오늘의 토큰 4타일 보강 — input/output 이미 있고 cache read/write 추가
    [ObservableProperty] private string _openCodeCacheReadLabel = "—";
    [ObservableProperty] private string _openCodeCacheWriteLabel = "—";

    // Antigravity Usage (v1.31.0) — per-model quota panel from Antigravity (Gemini Code Assist) IDE
    [ObservableProperty] private bool _antigravityHasData = false;
    [ObservableProperty] private bool _antigravityHasError = false;
    [ObservableProperty] private string _antigravityErrorMessage = "";
    [ObservableProperty] private string _antigravityTierName = "";       // e.g. "Gemini Code Assist"
    [ObservableProperty] private string _antigravityPaidTierName = "";   // e.g. "Gemini Code Assist in Google One AI Pro"
    // Google AI 크레딧 잔액 — 비어 있으면(크레딧 대상 아님) 게이지 아래 줄이 접힌다.
    [ObservableProperty] private string _antigravityAiCreditsText = "";
    [ObservableProperty] private string _antigravityAiCreditsNotice = "";
    [ObservableProperty] private System.Collections.Generic.IReadOnlyList<QuotaGaugeRow> _antigravityModels =
        System.Array.Empty<QuotaGaugeRow>();
    [ObservableProperty] private double _antigravityPercent = 0.0;
    // 상세 하단 안내 + 출처 — Codex 상세의 같은 자리(왼쪽 안내 / 오른쪽 출처)와 같은 구성.
    [ObservableProperty] private string _antigravityNote = Loc.ProviderAntigravityNote;
    [ObservableProperty] private string _antigravityDataSource = "";
    // 출처 문구는 언어가 바뀌면 다시 만들어야 하므로 완성된 문장 대신 재료(기기·관측 시각)를 들고 있는다.
    private (string Device, DateTimeOffset ObservedAt)? _antigravityQuotaOrigin;

    // 다른 PC 값을 보고 있을 때의 Claude·Codex 출처 문구를 언어 변경 때 다시 만들기 위한 재료(#141).
    // 문구가 지금 화면에 있는 그대로일 때만 바꾼다 — 그 사이 다른 안내(쿨다운 등)로 바뀌었으면 건드리지 않는다.
    private (string Device, DateTimeOffset ObservedAt)? _claudeQuotaOrigin;
    private UsageSyncMergedLocalTotals? _claudeQuotaOriginMerged;
    private string _claudeQuotaOriginNote = "";
    private (string Device, DateTimeOffset ObservedAt)? _codexQuotaOrigin;
    private UsageSyncMergedLocalTotals? _codexDataSourceMergedTotals;
    private string _codexDataSourceText = "";

    /// <summary>플랜 배지 문구 — Codex 의 플랜 라벨과 같은 자리에 쓴다. 요금제 이름이 없으면 tier 이름으로 대신한다.</summary>
    public string AntigravityPlanLabel =>
        string.IsNullOrWhiteSpace(AntigravityPaidTierName) ? AntigravityTierName : AntigravityPaidTierName;

    partial void OnAntigravityTierNameChanged(string value)
    {
        OnPropertyChanged(nameof(AntigravityPlanLabel));
        OnPropertyChanged(nameof(IsAntigravityPlanBadgeVisible));
    }

    partial void OnAntigravityPaidTierNameChanged(string value)
    {
        OnPropertyChanged(nameof(AntigravityPlanLabel));
        OnPropertyChanged(nameof(IsAntigravityPlanBadgeVisible));
    }

    // 구독 등급 배지 (v1.41.0) — 공급자마다 등급을 알아내는 출처가 다르지만 표시 규칙은 하나다:
    // 등급을 알아낸 공급자만 배지를 그리고, 모르는 공급자는 자리 자체를 비운다.
    //   Claude       ~/.claude/.credentials.json 의 subscriptionType + rateLimitTier
    //   Codex        세션 로그·API 의 rate_limits.plan_type, 없으면 ~/.codex/auth.json 의 id_token
    //   OpenCode     ~/.local/share/opencode/auth.json 에 저장된 OpenCode 로그인 항목
    //   Antigravity  loadCodeAssist 응답의 tier 이름
    [ObservableProperty]
    private string _claudePlanLabel = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpenCodePlanBadgeVisible))]
    private string _openCodePlanLabel = "";

    // Claude 계정 이름·조직(#218) — 등급 배지 줄 뒤에 흐린 색으로 붙인다. 출처는 ~/.claude.json 의 oauthAccount.
    [ObservableProperty]
    private string _claudeAccountLabel = "";

    [ObservableProperty]
    private bool _showClaudeAccount = true;

    // Claude 계정 별명(#307). 키는 휴대폰 계정 카드와 같은 Claude 계정 키(BuildClaudeMobileAccountKey).
    // 갱신·알림·동기화 경로가 백그라운드 스레드에서 읽으므로 고쳐 쓰지 않고 새 사전으로 통째 바꾼다(AccountAlias.With).
    // 바꾼 시각도 함께 둔다 — PC 간 동기화에서 더 최근에 바꾼 쪽을 따른다(#313). 지운 별명은 Alias "" 기록으로 남는다.
    private volatile IReadOnlyDictionary<string, AccountAliasEntry> _claudeAccountAliases = new Dictionary<string, AccountAliasEntry>();

    /// <summary>지금 로그인한 Claude 계정의 별명(설정 칸). 계정이 바뀌면 그 계정의 별명으로 바뀐다. 없으면 "".</summary>
    [ObservableProperty]
    private string _claudeAccountAlias = "";

    /// <summary>별명을 붙일 계정이 있는지 — 로그인해 계정 키를 알 때만 설정 칸을 쓸 수 있다.</summary>
    [ObservableProperty]
    private bool _canEditClaudeAccountAlias;

    partial void OnClaudePlanLabelChanged(string value) => NotifyClaudeBadgeChanged();
    partial void OnClaudeAccountLabelChanged(string value) => NotifyClaudeBadgeChanged();
    partial void OnClaudeAccountAliasChanged(string value) => NotifyClaudeBadgeChanged();
    partial void OnShowClaudeAccountChanged(bool value) => NotifyClaudeBadgeChanged();
    partial void OnShowPlanBadgeChanged(bool value) => NotifyClaudeBadgeChanged();

    private void NotifyClaudeBadgeChanged()
    {
        OnPropertyChanged(nameof(IsClaudePlanBadgeVisible));
        OnPropertyChanged(nameof(ClaudePlanBadgeText));
        OnPropertyChanged(nameof(ClaudeAccountBadgeText));
        OnPropertyChanged(nameof(ClaudePlanBadgeToolTip));
    }

    // 별명(#307)이 있으면 계정 이름 대신 별명을 보인다 — 휴대폰 카드·알림과 같은 이름.
    private ClaudeBadgeParts ClaudeBadge =>
        ComposeClaudeBadge(ShowPlanBadge, ClaudePlanLabel, ShowClaudeAccount, AccountAlias.Display(ClaudeAccountAlias, ClaudeAccountLabel));

    /// <summary>등급 배지 줄 — 등급이나 계정 중 하나라도 보이면 줄을 그린다.</summary>
    public bool IsClaudePlanBadgeVisible => ClaudeBadge.IsVisible;
    /// <summary>등급 부분("Claude Team 5x"). 강조색.</summary>
    public string ClaudePlanBadgeText => ClaudeBadge.Plan;
    /// <summary>계정 부분(" · 김민준 · Acme Corp", 별명이 있으면 " · 회사"). 흐린 색.</summary>
    public string ClaudeAccountBadgeText => ClaudeBadge.Account;
    /// <summary>
    /// 말줄임으로 잘린 줄의 전체 문구. 계정이 안 보이면 지금처럼 툴팁 없음.
    /// 별명을 보이고 있으면 원래 계정 이름을 괄호로 덧붙인다 — 별명만으로는 어느 로그인인지 확인할 수 없다.
    /// </summary>
    public string? ClaudePlanBadgeToolTip =>
        ComposeClaudeBadgeToolTip(ClaudeBadge, ClaudeAccountAlias, ClaudeAccountLabel);

    internal static string? ComposeClaudeBadgeToolTip(ClaudeBadgeParts badge, string? alias, string? accountLabel)
    {
        if (string.IsNullOrEmpty(badge.Account)) return null;
        var text = badge.Plan + badge.Account;
        return AccountAlias.Clean(alias).Length > 0 && !string.IsNullOrWhiteSpace(accountLabel)
            ? $"{text} ({accountLabel.Trim()})"
            : text;
    }

    internal readonly record struct ClaudeBadgeParts(string Plan, string Account)
    {
        public bool IsVisible => Plan.Length > 0 || Account.Length > 0;
    }

    /// <summary>
    /// 등급 배지 줄을 등급·계정 두 부분으로 나눈다. 둘 다 보이면 계정 앞에 " · " 를 붙이고,
    /// 등급을 끄고 계정만 켰으면 계정만 구분자 없이 보인다.
    /// </summary>
    internal static ClaudeBadgeParts ComposeClaudeBadge(
        bool showPlan, string? planLabel, bool showAccount, string? accountLabel)
    {
        var plan = showPlan && !string.IsNullOrWhiteSpace(planLabel) ? planLabel.Trim() : "";
        var account = showAccount && !string.IsNullOrWhiteSpace(accountLabel) ? accountLabel.Trim() : "";
        if (plan.Length > 0 && account.Length > 0) account = " · " + account;
        return new ClaudeBadgeParts(plan, account);
    }

    public bool IsCodexPlanBadgeVisible => ShowPlanBadge && !string.IsNullOrWhiteSpace(CodexPlanLabel);
    public bool IsOpenCodePlanBadgeVisible => ShowPlanBadge && !string.IsNullOrWhiteSpace(OpenCodePlanLabel);
    public bool IsAntigravityPlanBadgeVisible => ShowPlanBadge && !string.IsNullOrWhiteSpace(AntigravityPlanLabel);

    // 구분선+토큰 그리드를 함께 여닫는 기준. IsCodexUsageEmpty 만으로는 부족하다 — 요금제/한도는
    // 알고 있지만(HasData=true) 오늘 로컬 토큰 기록이 전혀 없어 세 라벨이 모두 "—" 인 경우가 있어,
    // 그때는 타일이 각자 접혀 빈 줄만 남고 구분선은 그대로 남는 문제가 있었다.
    public bool IsCodexTokenRowVisible => !IsCodexUsageEmpty &&
        (CodexInputLabel != Loc.QuotaUnknownMark || CodexOutputLabel != Loc.QuotaUnknownMark || CodexCacheReadLabel != Loc.QuotaUnknownMark);

    // Weather (v1.29.0)
    [ObservableProperty] private bool _weatherEnabled;
    [ObservableProperty] private bool _weatherShowInTrayTooltip = true;
    [ObservableProperty] private string _weatherLocationMode = "manual";
    [ObservableProperty] private string _weatherLocationName = "";
    [ObservableProperty] private string _weatherCountryCode = "";
    [ObservableProperty] private double? _weatherLatitude;
    [ObservableProperty] private double? _weatherLongitude;
    [ObservableProperty] private string _weatherTimezone = "auto";
    [ObservableProperty] private int _weatherRefreshIntervalMinutes = 30;
    [ObservableProperty] private bool _weatherDailyForecastEnabled = true;
    [ObservableProperty] private string _weatherDailyForecastTime = "07:30";
    [ObservableProperty] private bool _weatherConditionAlertsEnabled = true;
    [ObservableProperty] private int _weatherRainProbabilityThreshold = 70;
    [ObservableProperty] private double _weatherHighTemperatureThresholdC = 33;
    [ObservableProperty] private double _weatherLowTemperatureThresholdC = -10;
    [ObservableProperty] private double _weatherWindSpeedThresholdKmh = 50;
    [ObservableProperty] private bool _weatherOfficialAlertsEnabled = true;
    [ObservableProperty] private string _weatherStatusLabel = "";
    [ObservableProperty] private string _weatherTooltipLabel = "";
    [ObservableProperty] private bool _weatherHasError;
    [ObservableProperty] private string _weatherErrorMessage = "";
    [ObservableProperty] private string _weatherTemperatureLabel = "";
    [ObservableProperty] private string _weatherConditionLabel = "";
    [ObservableProperty] private string _weatherIcon = "•";

    // Weather data source (v1.37.0)
    [ObservableProperty] private string _weatherForecastSource = WeatherService.AutoSource;
    [ObservableProperty] private string _weatherForecastModel = OpenMeteoForecastProvider.AutoModel;

    /// <summary>
    /// 설정 파일에 남아 있는 알 수 없는 소스/모델 값(예전 버전, 손댄 JSON, 지원이 끊긴 모델)을
    /// 자동값으로 되돌린다. 그대로 두면 매 조회가 폴백을 타면서 첫 시도가 낭비된다.
    /// </summary>
    private static string NormalizeForecastSource(string? value) =>
        !string.IsNullOrWhiteSpace(value) && WeatherService.SelectableSources.Contains(value)
            ? value : WeatherService.AutoSource;

    private static string NormalizeForecastModel(string? value) =>
        !string.IsNullOrWhiteSpace(value) && OpenMeteoForecastProvider.SelectableModels.Contains(value)
            ? value : OpenMeteoForecastProvider.AutoModel;

    public bool WeatherHasLocation => WeatherEnabled
        && WeatherLatitude.HasValue && WeatherLongitude.HasValue
        && !string.IsNullOrEmpty(WeatherLocationName);
    public bool WeatherHasCurrent => WeatherHasLocation
        && !string.IsNullOrEmpty(WeatherTemperatureLabel);
    public string WeatherPopupLabel => WeatherHasLocation && !string.IsNullOrEmpty(WeatherTooltipLabel)
        ? $"📍 {WeatherTooltipLabel}" : "";
    public string WeatherShortLocation
    {
        get
        {
            if (string.IsNullOrEmpty(WeatherLocationName)) return "";

            // Single-segment names (e.g. "Seoul", or the new structured reverse-geocode
            // result) — show as-is.
            var parts = WeatherLocationName
                .Split(',')
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .ToArray();
            if (parts.Length <= 1) return parts.Length == 1 ? parts[0] : WeatherLocationName;

            // Migration path for users whose location was saved as the full
            // Nominatim display_name before v1.29.5 (e.g.
            // "헬로소프트 ..., 294-7, 하안로, 하안3동, 광명시, 경기도, ..., 대한민국").
            // Walk parts looking for a city-like administrative suffix.
            string[] citySuffixes = ["시", "구", "군", "City", "Town", "市", "区"];
            foreach (var p in parts)
            {
                foreach (var suf in citySuffixes)
                {
                    if (p.EndsWith(suf, StringComparison.OrdinalIgnoreCase))
                        return p;
                }
            }

            // Fallback: first non-numeric, non-postal segment.
            foreach (var p in parts)
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(p, @"^[\d\s\-]+$"))
                    return p;
            }

            return parts[0];
        }
    }
    public string LblWeatherSection => Loc.WeatherForecastTitle;

    // 5h window (Legacy/Compatibility - will keep for now to avoid breaking other parts)
    [ObservableProperty] private double _shortUsagePercent = 0;
    [ObservableProperty] private string _shortResetLabel = "";

    // 7d window (Legacy/Compatibility)
    [ObservableProperty] private double _longUsagePercent = 0;
    [ObservableProperty] private string _longResetLabel = "";

    // Today's local session stats
    [ObservableProperty] private long _todayInputTokens = 0;
    [ObservableProperty] private long _todayOutputTokens = 0;
    [ObservableProperty] private long _todayCacheRead = 0;
    [ObservableProperty] private long _todayCacheWrite = 0;
    [ObservableProperty] private string _sessionsLabel = "";

    // 오늘 세션 목록 — "오늘 N개 세션" 라벨을 눌러 펼친다. 목록은 이 PC 의 트랜스크립트에서만
    // 나오므로, 다중 PC 동기화가 켜져 있으면 합계 세션 수보다 짧을 수 있다(차이는 안내로 표시).
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSessionListEmpty))]
    private IReadOnlyList<SessionListItem> _todaySessions = [];

    [ObservableProperty] private bool _isSessionListExpanded = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SessionListMoreLabel))]
    private int _sessionListHiddenCount = 0;

    /// <summary>"+N개 더" 에 마우스를 올리면 보이는 잘린 세션 목록(#145). 잘린 것이 없으면 null(툴팁 없음).</summary>
    [ObservableProperty]
    private string? _sessionListMoreTooltip;

    /// <summary>세션 목록 툴팁에 세션 제목(첫 프롬프트)을 보일지(#145, 설정 > 트레이).</summary>
    [ObservableProperty]
    private bool _showSessionTitles = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SessionListNote))]
    private int _sessionListRemoteCount = 0;

    public bool IsSessionListEmpty => TodaySessions.Count == 0;
    public string SessionListMoreLabel => SessionListHiddenCount > 0 ? Loc.SessionListMore(SessionListHiddenCount) : "";
    public string SessionListNote => SessionListRemoteCount > 0 ? Loc.SessionListRemoteOnly(SessionListRemoteCount) : "";

    [ObservableProperty] private bool _hasRateLimitHit = false;
    [ObservableProperty] private string _rateLimitInfo = "";

    // Language
    [ObservableProperty] private string _selectedLanguage = "system";

    // Notification settings
    [ObservableProperty] private bool _notificationsEnabled;
    [ObservableProperty] private bool _notifyRateLimit;
    [ObservableProperty] private bool _notifyOnQuotaReset;
    [ObservableProperty] private bool _threshold50;
    [ObservableProperty] private bool _threshold75;
    [ObservableProperty] private bool _threshold90;
    [ObservableProperty] private bool _threshold100;
    [ObservableProperty] private string _ntfyTopic = "";
    [ObservableProperty] private bool _ntfySendFromThisPc = true;
    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private int _pollingIntervalMinutes;
    [ObservableProperty] private bool _usageSyncEnabled;
    [ObservableProperty] private string _usageSyncFolderPath = "";
    [ObservableProperty] private int _usageSyncApiSnapshotTtlMinutes = UsageSyncService.DefaultApiSnapshotTtlMinutes;
    [ObservableProperty] private int _usageSyncLocalSnapshotTtlHours = UsageSyncService.DefaultLocalSnapshotTtlHours;
    [ObservableProperty] private string _usageSyncStatusLabel = Loc.UsageSyncDisabled;

    // 휴대폰 연동(#220)
    [ObservableProperty] private bool _mobileEnabled;
    [ObservableProperty] private bool _mobileLan = true;
    [ObservableProperty] private bool _mobileTailscale = true;
    /// <summary>다른 기기에 보여 줄 이 PC 의 이름(#271). 비어 있으면 컴퓨터 이름.</summary>
    [ObservableProperty] private string _pcAlias = "";
    /// <summary>DPAPI 로 감싼 100milionseek 키(#306). 원문은 조회할 때만 풀어 쓴다.</summary>
    [ObservableProperty] private string _hmsApiKeyProtected = "";

    /// <summary>휴대폰 연동(서버·페어링·사용량 피드). 설정 창의 "휴대폰 연결" 창이 이것을 쓴다.</summary>
    public MobileLinkService Mobile { get; } = new();

    /// <summary>설정의 PC 이름을 반영할 곳(#274). 앱은 <see cref="PcName.Shared"/>, 테스트는 자기 인스턴스.</summary>
    private readonly PcNameSetting _pcName;

    // v1.27.0 표시 옵션 토글 (v1.41.0: Codex 전용 → 전 공급자 공통)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCodexPlanBadgeVisible))]
    [NotifyPropertyChangedFor(nameof(IsOpenCodePlanBadgeVisible))]
    [NotifyPropertyChangedFor(nameof(IsAntigravityPlanBadgeVisible))]
    private bool _showPlanBadge = true;
    [ObservableProperty] private bool _showAbsoluteResetTime = false;
    [ObservableProperty] private bool _showAntigravityThirdPartyQuota = false;
    // 크레딧 줄마다 표시 여부(#354) — 팝업 XAML 의 각 크레딧 줄이 자기 값을 본다.
    [ObservableProperty] private bool _showClaudeExtraCredits = true;
    [ObservableProperty] private bool _showConsoleCredits = true;
    [ObservableProperty] private bool _showCodexCredits = true;
    [ObservableProperty] private bool _showAntigravityCredits = true;
    [ObservableProperty] private bool _keepPopupAboveTaskbar = false;
    [ObservableProperty] private double _usagePanelOpacity = 0.94;

    // 절대 시각 토글 시 재포맷 위해 raw DateTimeOffset 보관 — API 재호출 없이 즉시 라벨 갱신
    private DateTimeOffset? _rawClaudeShortResetAt;
    private DateTimeOffset? _rawClaudeLongResetAt;
    // 이미 0% 로 내린 끝난 창의 리셋 시각(#372) — 매초 같은 창을 다시 내리지 않게.
    private DateTimeOffset? _droppedClaudeShortResetAt;
    private DateTimeOffset? _droppedClaudeLongResetAt;
    private DateTimeOffset? _rawCodexShortResetAt;
    private bool _rawCodexShortResetEstimated;
    private DateTimeOffset? _rawCodexLongResetAt;
    // Codex 창 길이는 계정/플랜마다 다르다(5시간 · 주간 …). 시간선 마커 위치는 이 길이로 역산한다.
    private TimeSpan _rawCodexShortWindow = TimeSpan.FromHours(5);
    private TimeSpan _rawCodexLongWindow = TimeSpan.FromDays(7);

    // History
    [ObservableProperty] private IReadOnlyList<DailyStats> _historyData = [];

    // 오늘 시간대별 토큰 (0~23시)
    [ObservableProperty] private long[] _hourlyTokens = new long[24];

    public string HistoryChartTitle => Loc.HistoryTitleFor("Claude");

    // 5시간 소진 예측
    [ObservableProperty] private string _shortDepletionLabel = "";

    // 7일 소진 예측
    [ObservableProperty] private string _longDepletionLabel = "";

    // 오늘 추정 비용 (API 기준 참고값)
    [ObservableProperty] private string _todayCostLabel = "";

    // Extra usage (purchased add-on)
    [ObservableProperty] private bool _extraUsageEnabled = false;
    [ObservableProperty] private bool _extraHasLimit = false;
    [ObservableProperty] private double _extraUsagePercent = 0;
    [ObservableProperty] private string _extraCreditsLabel = "";
    [ObservableProperty] private bool _isExtraOnlyMode = false; // 기본 사용량 100% 소진 후 추가 사용량만 표시

    public string LblExtraUsage => Loc.ExtraUsageTitle;
    public string LblAntigravityAiCredits => Loc.AntigravityAiCredits;
    public string LblAntigravityAiCreditsTip => Loc.AntigravityAiCreditsTip;

    private string? _lastKnownOrgUuid;

    // Update banner
    [ObservableProperty] private bool _updateAvailable = false;
    [ObservableProperty] private string _updateLabel = "";
    [ObservableProperty] private string _updateCheckLabel = "";
    [ObservableProperty] private bool _isUpdating = false;
    [ObservableProperty] private int _updateProgress = 0;
    [ObservableProperty] private string _updateStatusText = "";
    [ObservableProperty] private string _selectedProvider = UsageProviderKind.Claude;
    [ObservableProperty] private string _providerNote = "";
    [ObservableProperty] private string _trayDisplayMode = UsageProviderKind.Auto;
    [ObservableProperty] private string _effectiveTrayProvider = UsageProviderKind.Claude;
    [ObservableProperty] private bool _hideInactiveProviders = true;
    
    // Manual provider visibility toggles
    [ObservableProperty] private bool _isClaudeEnabled = true;
    [ObservableProperty] private bool _isCodexEnabled = true;
    [ObservableProperty] private bool _isOpenCodeEnabled = true;
    [ObservableProperty] private bool _isAntigravityEnabled = true;

    // Popup에서 한 번에 한 공급자만 상세 펼침 — 나머지는 컴팩트 행 (v1.25.0 신규)
    // 빈 문자열은 "자동 결정" 의미 — LoadSettings/EnsureValidFocusedProvider 가 즉시 채움
    [ObservableProperty] private string _focusedProvider = UsageProviderKind.Claude;
    [ObservableProperty] private bool _isClaudeFocused = true;
    [ObservableProperty] private bool _isCodexFocused = false;
    [ObservableProperty] private bool _isOpenCodeFocused = false;
    [ObservableProperty] private bool _isAntigravityFocused = false;
    [ObservableProperty] private bool _isHmsFocused = false;

    [ObservableProperty] private double _openCodePercent = 0;
    [ObservableProperty] private double _trayUsagePercent = 0;

    // Visibility control (IsClaudeActive → ClaudeVm.IsActive)
    [ObservableProperty] private bool _isCodexActive = false;
    [ObservableProperty] private bool _isOpenCodeActive = false;
    // IsClaudeUsageEmpty → ClaudeVm.IsUsageEmpty
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCodexTokenRowVisible))]
    private bool _isCodexUsageEmpty = true;
    [ObservableProperty] private bool _isCodexLoading = true;

    // Codex 토큰 4타일을 표시할지 판단하는 실제 기준(로컬 또는 동기화된 다른 기기 토큰 유무).
    // UpdateOverallStatus 가 IsCodexUsageEmpty 를 재계산할 때 이 값을 참조한다.
    private bool _codexHasTokenData;
    [ObservableProperty] private bool _isOpenCodeUsageEmpty = true;

    // IsClaudeSubscribed → ClaudeVm.IsSubscribed
    // 마지막 확인에서 찾은 업데이트. 버전·주소·노트를 한 객체로 바꿔 끼워서, 다른 스레드의 확인이 중간에 덮어써도
    // 서로 다른 버전의 값이 섞이지 않는다. 설치는 이 값을 그대로 쓰지 않고 받기 직전에 다시 확인한다(#300).
    private volatile UpdateService.UpdateInfo? _availableUpdate;
    private bool _isUpdateDialogOpen = false;
    public string CurrentVersionLabel => $"v{UpdateService.CurrentVersion.ToString(3)}";

    /// <summary>새 버전을 카운트다운 후 자동 설치할지 (설정).</summary>
    [ObservableProperty] private bool _autoUpdateEnabled = true;

    /// <summary>자동 설치까지의 대기 시간(초, 설정).</summary>
    [ObservableProperty] private int _autoUpdateCountdownSeconds = AppConstants.DefaultAutoUpdateCountdownSeconds;

    /// <summary>마지막 업데이트 확인 시각(로컬). null = 이번 실행에서 아직 확인 결과가 없음.</summary>
    private DateTime? _lastUpdateCheckAt;

    /// <summary>
    /// 마지막 확인 결과 문구를 지연 평가로 보관한다. 완성된 문자열을 캐시해 두면 사용자가 표시 언어를
    /// 바꿨을 때 이 툴팁만 이전 언어로 남는다.
    /// </summary>
    private Func<string>? _lastUpdateCheckStatus;

    /// <summary>푸터 버전 툴팁 — 시작 시 확인이 실제로 돌았는지 사용자가 눈으로 확인할 수 있는 유일한 지점.</summary>
    public string UpdateCheckTooltip =>
        _lastUpdateCheckAt is null || _lastUpdateCheckStatus is null
            ? Loc.UpdateCheckNotYetRun
            : Loc.LastUpdateCheck(_lastUpdateCheckAt.Value.ToString("yyyy-MM-dd HH:mm"), _lastUpdateCheckStatus());

    public string? RawApiResponse { get; private set; }

    // Localized static labels
    public string LblAppTitle        => Loc.AgentUsageTitle;
    public string LblApiQuota        => Loc.ApiQuota;
    public string LblTodayTokens     => Loc.TodayTokens;
    public string LblSessionListEmpty => Loc.SessionListEmpty;
    public string LblFiveHour        => Loc.FiveHourWindow;
    public string LblSevenDay        => Loc.SevenDayWindow;
    public string LblInput           => Loc.Input;
    public string LblOutput          => Loc.Output;
    public string LblCacheRead       => Loc.CacheRead;
    public string LblCacheWrite      => Loc.CacheWrite;
    public string LblTokens          => Loc.Tokens;
    public string LblHistory         => Loc.HistoryTitle;
    public string LblRefresh         => Loc.Refresh;
    public string LblSettings        => Loc.Settings;
    public string LblQuit            => Loc.Quit;
    public string LblRefreshing      => Loc.Refreshing;
    public string LblNotifications   => Loc.Notifications;
    public string LblNotiEnabled     => Loc.NotificationsEnabled;
    public string LblNotiRateLimit   => Loc.NotifyRateLimit;
    public string LblThresholds      => Loc.ThresholdsLabel;
    public string LblNtfyTopic       => Loc.NtfyTopic;
    public string LblNtfyPlaceholder => Loc.NtfyPlaceholder;

    // ntfy 발송 대상 토픽: 이 PC에서 발송 비활성화 시 빈 문자열 반환
    private string NtfyTopicEffective => NtfySendFromThisPc ? NtfyTopic : "";
    public string LblExtraCredits    => Loc.ExtraCreditsLabel;
    public string LblCheckUpdate     => Loc.CheckUpdate;
    public string LblClaudeNoUsage   => Loc.ClaudeNoUsageToday;
    public string LblCodexNoUsage    => IsCodexLoading ? Loc.CodexLoading : Loc.CodexNoUsageToday;
    public string LblCodexSignInExpired => Loc.CodexSignInExpiredNotice;
    public string LblCodexCredits => Loc.CodexCredits;
    public string LblCodexCreditsTip => Loc.CodexCreditsTip;
    public string LblConsoleCredits => Loc.ConsoleCredits;
    public string LblConsoleCreditsTip => $"{Loc.ConsoleCreditsTip}\n{Loc.ConsoleKeyCostsClickTip}";
    public string LblConsoleCreditsSignedOut => Loc.ConsoleCreditsSignedOut;
    public string LblConsoleCreditsReconnect => Loc.ConsoleCreditsReconnect;
    public string LblOpenCodeNoUsage => Loc.OpenCodeNoUsageToday;
    public string LblHmsSection      => Loc.HmsSectionTitle;
    public string LblVisibleProviders => Loc.VisibleProviders;
    public string DisclaimerText     => SelectedProvider == UsageProviderKind.Claude ? Loc.Disclaimer : Loc.GenericDisclaimer;

    // Tooltips
    public string TipInput      => Loc.InputTooltip;
    public string TipOutput     => Loc.OutputTooltip;
    public string TipCacheRead  => Loc.CacheReadTooltip;
    public string TipCacheWrite => Loc.CacheWriteTooltip;

    public MainViewModel(UsageApiService api, CredentialService credentials,
                         SessionMonitor session, CodexUsageMonitor codex,
                         OpenCodeUsageMonitor openCode, AntigravityUsageMonitor antigravity,
                         NotificationService notifier, SettingsService settingsService,
                         UpdateService updater, HistoryService history,
                         UsageSyncService usageSync,
                         WeatherService weather, WeatherAlertService weatherAlert,
                         OpenCodeWebUsageService? openCodeWebUsage = null,
                         ClaudeAccountProfileReader? claudeAccount = null,
                         HmsUsageService? hmsUsage = null,
                         ClaudeConsoleCreditService? consoleCredits = null,
                         PcNameSetting? pcName = null)
    {
        _pcName = pcName ?? PcName.Shared;
        _refresh = new CoalescedRefresh(RefreshOnceAsync);
        _consoleCredits = consoleCredits;
        _api = api;
        _credentials = credentials;
        _claudeAccount = claudeAccount ?? new ClaudeAccountProfileReader();
        _session = session;
        _codex = codex;
        _openCode = openCode;
        _antigravity = antigravity;
        _notifier = notifier;
        _settingsService = settingsService;
        _updater = updater;
        _history = history;
        _usageSync = usageSync;
        _lastClaudeQuota = new LastClaudeQuotaCache(System.IO.Path.Combine(usageSync.AppDataDirectory, LastClaudeQuotaCache.FileName));
        _weather = weather;
        _weatherAlert = weatherAlert;

        AntigravityVm = new AntigravityViewModel(antigravity);
        WeatherVm = new WeatherViewModel(weather, weatherAlert);
        OpenCodeVm = new OpenCodeViewModel(openCode, history, openCodeWebUsage);
        HmsVm = new HmsViewModel(hmsUsage);
        CodexVm = new CodexViewModel(codex, history);
        ClaudeVm = new ClaudeViewModel();

        // 계정 전환 자동 감지: credentials 파일 변경 → 새로고침
        _credentials.CredentialsChanged += OnCredentialsChanged;

        // 언어 변경 시 모든 바인딩 갱신.
        // Loc.LanguageChanged 는 static 이벤트라 구독을 놓으면 Dispose 후에도 이 인스턴스가 계속 붙어 있는다.
        // 그러면 종료 중처럼 Application.Current 가 사라진 시점의 언어 변경이 NullReferenceException 이 된다.
        Loc.LanguageChanged += OnLanguageChanged;

        // _timer 초기화는 LoadSettings 이전에 필요 (ApplyPollingInterval에서 사용)
        _timer = new Timer(AppConstants.PollingIntervalMs); // 2 minutes — API has rate limits
        _timer.Elapsed += async (_, _) => await RefreshAsync();
        _timer.AutoReset = true;

        LoadSettings();

        _countdownTimer = new Timer(1_000);
        _countdownTimer.Elapsed += (_, _) =>
        {
            if (_secondsUntilRefresh > 0)
                _secondsUntilRefresh--;
            var s = _secondsUntilRefresh;
            var label = s >= 60 ? $"{s / 60}:{s % 60:D2}" : $"{s}s";
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                NextRefreshLabel = label;
                // 10분 미만일 때 리셋 라벨도 1초마다 업데이트
                UpdateResetLabelsIfNeeded();
            });
        };
        _countdownTimer.AutoReset = true;

        _updateTimer = new Timer(AppConstants.UpdateCheckIntervalMs); // 24 hours
        _updateTimer.Elapsed += async (_, _) => await CheckForUpdateAsync();
        _updateTimer.AutoReset = true;

        _idleUpdateTimer = new Timer(AppConstants.IdleUpdatePollMs) { AutoReset = true };
        _idleUpdateTimer.Elapsed += async (_, _) => await OfferUpdateIfIdleAsync();
    }

    private void OnCredentialsChanged()
    {
        // 구독 상태 재확인 (credentials 변경 시 subscriptionType 갱신)
        UpdateClaudeSubscription();
        
        if (SelectedProvider != UsageProviderKind.Claude) return;
        // 아래에서 바로 새로고침하므로 "터미널에서 로그인" 뒤의 폴링 감시는 중복이다(#180).
        CancelClaudeLoginWatch();
        // 계정 전환 감지 — 히스토리를 새 계정으로 전환하고 즉시 새로고침
        var orgUuid = CurrentClaudeOrgUuid();
        _history.SetScope(UsageProviderKind.Claude, orgUuid);
        // 계정 전환 시 rate-limit 대기를 초기화 — 새 계정은 독립적으로 조회
        _apiRetryAfter = DateTimeOffset.MinValue;
        _api.ResetFailureBackoff();
        // 타이머 카운트다운 리셋 + 즉시 새로고침
        _ = System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
            await RefreshAsync());
    }

    private void LoadSettings()
    {
        var s = _settingsService.Load();
        SelectedProvider = UsageProviderKind.IsValid(s.SelectedProvider) ? s.SelectedProvider : UsageProviderKind.Claude;
        SelectedLanguage = s.Language ?? "system";
        Loc.SetLanguage(SelectedLanguage);
        NotificationsEnabled = s.Enabled;
        NotifyRateLimit = s.NotifyOnRateLimit;
        NotifyOnQuotaReset = s.NotifyOnQuotaReset;
        Threshold50  = s.Thresholds.Contains(50);
        Threshold75  = s.Thresholds.Contains(75);
        Threshold90  = s.Thresholds.Contains(90);
        Threshold100 = s.Thresholds.Contains(100);
        NtfyTopic           = s.NtfyTopic;
        NtfySendFromThisPc  = s.NtfySendFromThisPc;
        StartWithWindows    = s.StartWithWindows;
        AutoUpdateEnabled          = s.AutoUpdateEnabled;
        AutoUpdateCountdownSeconds = ClampAutoUpdateCountdown(s.AutoUpdateCountdownSeconds);
        PollingIntervalMinutes = s.PollingIntervalMinutes;
        UsageSyncEnabled = s.UsageSyncEnabled;
        UsageSyncFolderPath = s.UsageSyncFolderPath ?? "";
        UsageSyncApiSnapshotTtlMinutes = Math.Max(1, s.UsageSyncApiSnapshotTtlMinutes);
        UsageSyncLocalSnapshotTtlHours = Math.Max(1, s.UsageSyncLocalSnapshotTtlHours);
        RefreshUsageSyncStatus();
        MobileEnabled = s.MobileEnabled;
        MobileLan = s.MobileLan;
        MobileTailscale = s.MobileTailscale;
        HmsApiKeyProtected = s.HmsApiKeyProtected ?? "";
        PcAlias = PcName.Clean(s.PcAlias, PcName.MaxAliasLength);
        // 지금 계정의 별명은 아래 UpdateClaudeSubscription 이 계정을 읽은 뒤 고른다.
        _claudeAccountAliases = AccountAlias.FromSettings(s.ClaudeAccountAliases, s.ClaudeAccountAliasUpdatedAt);
        TrayDisplayMode =UsageProviderKind.IsValid(s.TrayDisplayMode) ? s.TrayDisplayMode : UsageProviderKind.Auto;
        HideInactiveProviders = s.HideInactiveProviders;

        // Manual provider visibility
        IsClaudeEnabled   = s.VisibleProviders.Contains(UsageProviderKind.Claude);
        IsCodexEnabled    = s.VisibleProviders.Contains(UsageProviderKind.Codex);
        IsOpenCodeEnabled = s.VisibleProviders.Contains(UsageProviderKind.OpenCode);
        IsAntigravityEnabled = s.VisibleProviders.Contains(UsageProviderKind.Antigravity);

        // Popup focused provider — 빈 값/유효하지 않으면 자동 결정
        FocusedProvider = string.IsNullOrEmpty(s.FocusedProvider) ? UsageProviderKind.Claude : s.FocusedProvider;
        EnsureValidFocusedProvider();

        // v1.27.0 표시 옵션
        ShowPlanBadge         = s.ShowPlanBadge;
        ShowClaudeAccount     = s.ShowClaudeAccount;
        ShowSessionTitles     = s.ShowSessionTitles;
        ShowAbsoluteResetTime = s.ShowAbsoluteResetTime;
        ShowAntigravityThirdPartyQuota = s.ShowAntigravityThirdPartyQuota;
        ShowClaudeExtraCredits = s.ShowClaudeExtraCredits;
        ShowConsoleCredits = s.ShowConsoleCredits;
        ShowCodexCredits = s.ShowCodexCredits;
        ShowAntigravityCredits = s.ShowAntigravityCredits;
        KeepPopupAboveTaskbar = s.KeepPopupAboveTaskbar;
        UsagePanelOpacity = Math.Clamp(s.UsagePanelOpacity <= 0 ? 0.94 : s.UsagePanelOpacity, 0.5, 1.0);

        // 현재 로그인된 계정의 orgUuid로 히스토리 경로 초기화
        ApplySelectedProviderScope();

        // Apply polling interval
        ApplyPollingInterval();

        // Weather settings
        WeatherEnabled                = s.WeatherEnabled;
        WeatherShowInTrayTooltip      = s.WeatherShowInTrayTooltip;
        WeatherLocationMode           = s.WeatherLocationMode;
        WeatherLocationName            = s.WeatherLocationName;
        WeatherCountryCode            = s.WeatherCountryCode;
        WeatherLatitude               = s.WeatherLatitude;
        WeatherLongitude              = s.WeatherLongitude;
        WeatherTimezone               = s.WeatherTimezone;
        WeatherRefreshIntervalMinutes = s.WeatherRefreshIntervalMinutes;
        WeatherDailyForecastEnabled   = s.WeatherDailyForecastEnabled;
        WeatherDailyForecastTime      = s.WeatherDailyForecastTime;
        WeatherConditionAlertsEnabled = s.WeatherConditionAlertsEnabled;
        WeatherRainProbabilityThreshold   = s.WeatherRainProbabilityThreshold;
        WeatherHighTemperatureThresholdC  = s.WeatherHighTemperatureThresholdC;
        WeatherLowTemperatureThresholdC   = s.WeatherLowTemperatureThresholdC;
        WeatherWindSpeedThresholdKmh      = s.WeatherWindSpeedThresholdKmh;
        WeatherOfficialAlertsEnabled      = s.WeatherOfficialAlertsEnabled;
        WeatherForecastSource             = NormalizeForecastSource(s.WeatherForecastSource);
        WeatherForecastModel              = NormalizeForecastModel(s.WeatherForecastModel);

        // Check Claude subscription status from stored credentials
        UpdateClaudeSubscription();
    }

    partial void OnSelectedProviderChanged(string value)
    {
        ApplySelectedProviderScope();

        ProviderNote = value switch
        {
            UsageProviderKind.Codex     => Loc.ProviderCodexNote,
            UsageProviderKind.OpenCode  => Loc.ProviderOpenCodeNote,
            _ => ""
        };
    }

    /// <summary>
    /// FocusedProvider 변경 시 IsXxxFocused 부울들을 동기화.
    /// (UsagePopup.xaml 의 Visibility 바인딩이 이 부울들을 본다)
    /// </summary>
    partial void OnFocusedProviderChanged(string value)
    {
        IsClaudeFocused   = value == UsageProviderKind.Claude;
        IsCodexFocused    = value == UsageProviderKind.Codex;
        IsOpenCodeFocused = value == UsageProviderKind.OpenCode;
        IsAntigravityFocused = value == UsageProviderKind.Antigravity;
        IsHmsFocused = value == HmsFocusKey;
    }

    /// <summary>
    /// FocusedProvider 가 비어있거나 비활성화/숨김 공급자를 가리키면 안전한 값으로 폴백.
    /// 우선순위: Claude → Codex → OpenCode → Antigravity (활성된 것 중 첫 번째).
    /// </summary>
    private void EnsureValidFocusedProvider()
    {
        bool IsEnabledFor(string p) => p switch
        {
            UsageProviderKind.Claude    => IsClaudeEnabled,
            UsageProviderKind.Codex     => IsCodexEnabled,
            UsageProviderKind.OpenCode  => IsOpenCodeEnabled,
            UsageProviderKind.Antigravity => IsAntigravityEnabled,
            _ => false
        };

        // 빈 문자열은 "모두 접힘" 상태로 허용
        if (string.IsNullOrEmpty(FocusedProvider))
            return;

        // DeepSeek(100milionseek) 섹션은 키가 있는 동안만 펼침 대상이다(#311).
        if (FocusedProvider == HmsFocusKey && !string.IsNullOrEmpty(HmsApiKeyProtected))
            return;

        if (UsageProviderKind.IsValid(FocusedProvider) &&
            IsEnabledFor(FocusedProvider))
        {
            return; // 현재 값 유효
        }

        // 폴백 — 유효하지 않은 공급자거나 비활성된 공급자를 가리킬 때만
        if (IsClaudeEnabled)        FocusedProvider = UsageProviderKind.Claude;
        else if (IsCodexEnabled)    FocusedProvider = UsageProviderKind.Codex;
        else if (IsOpenCodeEnabled) FocusedProvider = UsageProviderKind.OpenCode;
        else if (IsAntigravityEnabled) FocusedProvider = UsageProviderKind.Antigravity;
        else                        FocusedProvider = UsageProviderKind.Claude; // 모두 비활성 시 최후 폴백
    }

    private void ApplySelectedProviderScope()
    {
        switch (SelectedProvider)
        {
            case UsageProviderKind.Codex:
                _history.SetScope(UsageProviderKind.Codex, null);
                break;
            case UsageProviderKind.OpenCode:
                _history.SetScope(UsageProviderKind.OpenCode, null);
                break;
            default:
                _history.SetScope(UsageProviderKind.Claude, CurrentClaudeOrgUuid());
                break;
        }
    }

    /// <summary>
    /// Apply the polling interval from settings or default.
    /// </summary>
    public void ApplyPollingInterval()
    {
        var interval = PollingIntervalMinutes > 0 
            ? PollingIntervalMinutes * 60_000 
            : AppConstants.PollingIntervalMs;
        _timer.Interval = interval;
    }

    public void RefreshUsageSyncStatus()
    {
        if (!UsageSyncEnabled)
        {
            UsageSyncStatusLabel = Loc.UsageSyncDisabled;
            return;
        }

        if (string.IsNullOrWhiteSpace(UsageSyncFolderPath))
        {
            UsageSyncStatusLabel = Loc.UsageSyncFolderRequired;
            return;
        }

        // 동기화가 실패한 provider 가 남아 있으면 그 이유를 보인다(#113) — 설정 창을 열 때마다 이 함수가 불려 예전에는
        // 실패 문구가 늘 "준비됨" 으로 덮여, 공유 폴더가 오프라인·권한 없음이어도 설정 화면에서는 알 수 없었다.
        string? failure;
        lock (_usageSyncFailures) failure = _usageSyncFailures.Values.LastOrDefault();
        UsageSyncStatusLabel = failure != null
            ? Loc.UsageSyncFailed(failure)
            : System.IO.Directory.Exists(UsageSyncFolderPath)
                ? Loc.UsageSyncReady
                : Loc.UsageSyncFolderWillBeCreated;
    }

    partial void OnUsageSyncEnabledChanged(bool value)
    {
        ClearUsageSyncFailures();
        RefreshUsageSyncStatus();
    }

    partial void OnUsageSyncFolderPathChanged(string value)
    {
        ClearUsageSyncFailures();
        RefreshUsageSyncStatus();
    }

    /// <summary>
    /// 동기화에 실패한 provider 와 그 이유(#113). 공급자마다 따로 쓰고 읽으므로 한 provider 의 실패를 다음 provider 의 성공이
    /// 덮지 않게 provider 별로 들고, 그 provider 가 다시 성공하면 지운다. 공유 폴더·PC 직접 동기화 어느 쪽 실패든 담는다.
    /// </summary>
    private readonly Dictionary<string, string> _usageSyncFailures = new(StringComparer.OrdinalIgnoreCase);

    private void ClearUsageSyncFailures()
    {
        lock (_usageSyncFailures) _usageSyncFailures.Clear();
    }

    private void MarkUsageSyncFailed(string provider, Exception ex)
    {
        lock (_usageSyncFailures)
        {
            _usageSyncFailures.Remove(provider);
            _usageSyncFailures[provider] = ex.Message;
        }
        // 같은 이유는 실행 중 한 번만 — 폴더가 오프라인이면 2분마다 같은 예외가 난다.
        DiagnosticLog.Once($"sync-failed:{provider}:{ex.GetType().Name}:{ex.Message}",
            $"usage sync failed for {provider}: {ex.GetType().Name}: {ex.Message}");
#if DEBUG
        Debug.WriteLine($"[MainViewModel] {provider} usage sync failed: {ex}");
#endif
        RefreshUsageSyncStatus();
    }

    private void MarkUsageSyncSucceeded(string provider)
    {
        bool removed;
        lock (_usageSyncFailures) removed = _usageSyncFailures.Remove(provider);
        if (removed || UsageSyncStatusLabel != Loc.UsageSyncReady) RefreshUsageSyncStatus();
    }

    // 로딩 상태가 바뀌면 placeholder 문구(조회 중 ↔ 오늘 사용 없음)를 다시 계산한다.
    partial void OnIsCodexLoadingChanged(bool value) => OnPropertyChanged(nameof(LblCodexNoUsage));

    /// <summary>
    /// 자격 파일의 subscriptionType 으로 유료 구독 여부와 등급 배지를 갱신한다.
    /// 유료 구독(pro·max·team …)이면 0% 사용이어도 Claude 섹션을 남긴다.
    /// 파일이 있는데 읽지 못했으면(Claude Code 가 쓰는 도중 등) 직전 값을 유지한다 — 일시적 실패로
    /// 구독 중인 섹션이 접혔다 펴지는 깜빡임을 막는다. 파일이 없으면 로그아웃으로 확정해 반영한다.
    /// 계정 이름·조직(#218)도 여기서 함께 다시 읽는다 — 자격 파일 변경(계정 전환)과 정기 새로고침 모두 이 경로를 지난다.
    /// 로그아웃으로 자격 파일이 없으면 ~/.claude.json 에 프로필이 남아 있어도 보이지 않는다.
    /// </summary>
    private void UpdateClaudeSubscription()
    {
        if (!_credentials.TryGetSubscriptionInfo(out var info))
            return;
        ClaudeVm.IsSubscribed = IsPaidClaudeSubscription(info.SubscriptionType);
        var (planType, planTier) = ChooseClaudePlan(info, _claudeAccount.GetPlan(),
            _credentials.GetOrganizationUuid(), _claudeAccount.GetOrganizationUuid());
        ClaudePlanLabel = PlanLabels.Claude(planType, planTier);
        ClaudeAccountLabel = _credentials.HasCredentials() ? _claudeAccount.GetLabel() : "";
        RefreshClaudeAccountAlias();
    }

    /// <summary>
    /// Input : 자격 파일의 요금제, ~/.claude.json 프로필의 요금제, 두 파일의 조직 UUID
    /// Output: 배지에 쓸 (요금제, 한도 등급)
    /// 핵심 로직: 자격 파일 값은 로그인 때 받은 것이라 요금제를 바꿔도 다시 로그인하기 전까지 옛 값일 수 있다(#149). 프로필은
    ///           Claude Code 가 주기적으로 다시 받으므로 읽을 수 있으면 프로필을 쓴다. 단 두 파일이 서로 다른 조직을 가리키면(계정을
    ///           막 바꿔 한쪽만 새것) 자격 파일을 믿는다. 자격 파일에 조직이 없으면(최근 Claude Code, #275) 같은 계정으로 본다.
    ///           배지 문구에만 쓴다 — 구독 여부(섹션 표시)는 자격 파일 기준 그대로다.
    /// </summary>
    internal static (string? Type, string? Tier) ChooseClaudePlan(
        (string? SubscriptionType, string? RateLimitTier) credentials, (string? Type, string? Tier) profile,
        string? credentialsOrgUuid, string? profileOrgUuid)
    {
        var sameAccount = string.IsNullOrEmpty(credentialsOrgUuid) || string.IsNullOrEmpty(profileOrgUuid)
            || string.Equals(credentialsOrgUuid, profileOrgUuid, StringComparison.OrdinalIgnoreCase);
        return profile.Type is not null && sameAccount
            ? (profile.Type, profile.Tier ?? credentials.RateLimitTier)
            : (credentials.SubscriptionType, credentials.RateLimitTier);
    }

    /// <summary>
    /// 지금 로그인한 계정의 별명(#307)을 설정 칸·배지에 반영한다. 계정 전환·로그아웃도 이 경로를 지난다 —
    /// 계정 키를 모르면(로그아웃) 칸을 잠그고 비운다.
    /// </summary>
    private void RefreshClaudeAccountAlias()
    {
        var key = CurrentClaudeMobileAccountKey();
        CanEditClaudeAccountAlias = key is not null;
        ClaudeAccountAlias = AccountAlias.Find(_claudeAccountAliases, key);
    }

    /// <summary>
    /// Input : 설정 창 별명 칸의 값
    /// Output: 바뀌었으면 true(호출자가 저장한다 — 설정 창은 다른 칸처럼 Setting_Changed 로 저장·새로고침한다)
    /// 핵심 로직: 지금 로그인한 계정에만 붙인다(#307). 계정 키를 모르면(로그아웃) 아무것도 하지 않는다.
    ///           빈 값은 그 계정의 별명을 지운다 — 다시 계정 이름이 보인다. 다른 계정의 별명은 그대로 둔다.
    /// </summary>
    public bool SetClaudeAccountAlias(string? alias)
    {
        var key = CurrentClaudeMobileAccountKey();
        if (key is null) return false;
        var clean = AccountAlias.Clean(alias);
        if (clean == AccountAlias.Find(_claudeAccountAliases, key)) return false;
        _claudeAccountAliases = AccountAlias.With(_claudeAccountAliases, key, clean, DateTimeOffset.UtcNow);
        ClaudeAccountAlias = clean;
        return true;
    }

    /// <summary>
    /// ~/.claude/.credentials.json 의 <c>claudeAiOauth.subscriptionType</c>("pro"·"max"·"free" …) 이
    /// 유료 구독을 가리키는지. 값이 없으면(로그아웃·필드 부재) 구독으로 치지 않는다 —
    /// 모르는 상태를 구독으로 단정하면 쓰지도 않는 공급자 섹션이 계속 남는다.
    /// </summary>
    internal static bool IsPaidClaudeSubscription(string? subscriptionType) =>
        !string.IsNullOrWhiteSpace(subscriptionType)
        && !string.Equals(subscriptionType, "free", StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    public void SaveSettings()
    {
        var thresholds = new List<int>();
        if (Threshold50)  thresholds.Add(50);
        if (Threshold75)  thresholds.Add(75);
        if (Threshold90)  thresholds.Add(90);
        if (Threshold100) thresholds.Add(100);

        var visibleProviders = new List<string>();
        var (claudeAliases, claudeAliasTimes) = AccountAlias.ToSettings(_claudeAccountAliases);
        if (IsClaudeEnabled)   visibleProviders.Add(UsageProviderKind.Claude);
        if (IsCodexEnabled)    visibleProviders.Add(UsageProviderKind.Codex);
        if (IsOpenCodeEnabled) visibleProviders.Add(UsageProviderKind.OpenCode);
        if (IsAntigravityEnabled) visibleProviders.Add(UsageProviderKind.Antigravity);

        // 디스크에서만 바뀌는 값(SkippedVersion·AutoUpdateAttemptedVersion 등)은 보존한다. 읽기부터 쓰기까지 한 잠금 안에서
        // 해야 그 사이 다른 스레드가 기록한 값(자동 업데이트 시도 표식 등)을 옛 값으로 덮어쓰지 않는다(#331).
        var saved = _settingsService.Update(existing => new NotificationSettings
        {
            SelectedProvider = SelectedProvider,
            Language = SelectedLanguage,
            Enabled = NotificationsEnabled,
            NotifyOnRateLimit = NotifyRateLimit,
            NotifyOnQuotaReset = NotifyOnQuotaReset,
            Thresholds = thresholds,
            NtfyTopic = NtfyTopic.Trim(),
            NtfySendFromThisPc = NtfySendFromThisPc,
            StartWithWindows = StartWithWindows,
            SkippedVersion = existing.SkippedVersion,
            AutoUpdateAttemptedVersion = existing.AutoUpdateAttemptedVersion,
            FirewallCheckedExe = existing.FirewallCheckedExe,
            AutoUpdateEnabled = AutoUpdateEnabled,
            AutoUpdateCountdownSeconds = ClampAutoUpdateCountdown(AutoUpdateCountdownSeconds),
            PollingIntervalMinutes = PollingIntervalMinutes,
            UsageSyncEnabled = UsageSyncEnabled,
            UsageSyncFolderPath = UsageSyncFolderPath.Trim(),
            UsageSyncApiSnapshotTtlMinutes = Math.Max(1, UsageSyncApiSnapshotTtlMinutes),
            UsageSyncLocalSnapshotTtlHours = Math.Max(1, UsageSyncLocalSnapshotTtlHours),
            TrayDisplayMode = TrayDisplayMode,
            HideInactiveProviders = HideInactiveProviders,
            VisibleProviders = visibleProviders,
            ProviderSettingsVersion = NotificationSettings.CurrentProviderSettingsVersion,
            FocusedProvider = FocusedProvider,
            ShowPlanBadge = ShowPlanBadge,
            ShowClaudeAccount = ShowClaudeAccount,
            ShowSessionTitles = ShowSessionTitles,
            ShowAbsoluteResetTime = ShowAbsoluteResetTime,
            ShowAntigravityThirdPartyQuota = ShowAntigravityThirdPartyQuota,
            ShowClaudeExtraCredits = ShowClaudeExtraCredits,
            ShowConsoleCredits = ShowConsoleCredits,
            ShowCodexCredits = ShowCodexCredits,
            ShowAntigravityCredits = ShowAntigravityCredits,
            KeepPopupAboveTaskbar = KeepPopupAboveTaskbar,
            UsagePanelOpacity = UsagePanelOpacity,
            // 추적 필드 보존 — settings 저장 시 매번 잃지 않도록
            OAuthNotAllowedFirstSeenUtc = existing.OAuthNotAllowedFirstSeenUtc,

            // Weather settings
            WeatherEnabled                = WeatherEnabled,
            WeatherShowInTrayTooltip      = WeatherShowInTrayTooltip,
            WeatherLocationMode           = WeatherLocationMode,
            WeatherLocationName            = WeatherLocationName,
            WeatherCountryCode            = WeatherCountryCode,
            WeatherLatitude               = WeatherLatitude,
            WeatherLongitude              = WeatherLongitude,
            WeatherTimezone               = WeatherTimezone,
            WeatherRefreshIntervalMinutes = WeatherRefreshIntervalMinutes,
            WeatherDailyForecastEnabled   = WeatherDailyForecastEnabled,
            WeatherDailyForecastTime      = WeatherDailyForecastTime,
            WeatherConditionAlertsEnabled = WeatherConditionAlertsEnabled,
            WeatherRainProbabilityThreshold   = WeatherRainProbabilityThreshold,
            WeatherHighTemperatureThresholdC  = WeatherHighTemperatureThresholdC,
            WeatherLowTemperatureThresholdC   = WeatherLowTemperatureThresholdC,
            WeatherWindSpeedThresholdKmh      = WeatherWindSpeedThresholdKmh,
            WeatherOfficialAlertsEnabled      = WeatherOfficialAlertsEnabled,
            WeatherForecastSource             = WeatherForecastSource,
            WeatherForecastModel              = WeatherForecastModel,

            MobileEnabled      = MobileEnabled,
            MobileLan          = MobileLan,
            MobileTailscale    = MobileTailscale,
            HmsApiKeyProtected = HmsApiKeyProtected,
            PcAlias            = PcName.Clean(PcAlias, PcName.MaxAliasLength),
            ClaudeAccountAliases = claudeAliases,
            ClaudeAccountAliasUpdatedAt = claudeAliasTimes,
            // 파일에서만 바꾸는 값은 디스크 값을 보존한다.
            MobilePort         = existing.MobilePort,
            MobileBindLoopback = existing.MobileBindLoopback,
            // 더 새 버전이 쓴 모르는 키도 그대로 둔다(#89).
            UnknownFields = existing.UnknownFields,
        })!;
        ApplyMobileSettings(saved);
    }

    /// <summary>
    /// Input : 방금 저장한 설정
    /// Output: 없음
    /// 핵심 로직: 서버 시작·중지와 함께, 화면에서 끈 provider 를 휴대폰 피드에서도 바로 뺀다 —
    ///           끈 provider 는 더 갱신되지 않으므로 그냥 두면 휴대폰에 6시간 동안 옛 값이 남는다.
    /// </summary>
    private void ApplyMobileSettings(NotificationSettings settings)
    {
        // 이름은 휴대폰 연동을 꺼도 쓰인다(공유 폴더 스냅샷·ntfy 알림) — 연동 적용이 실패해도 먼저 반영한다.
        // 시작할 때도 첫 새로고침 전에 이 함수를 거치므로 첫 알림부터 설정한 이름이 나간다.
        var previousName = _pcName.Current;
        _pcName.SetAlias(settings.PcAlias);
        try
        {
            // 이름이 바뀌면 열린 휴대폰·PC 연결에 바로 한 번 보낸다(#274) — 사용량이 그대로면 하트비트(60초)까지 옛 이름이 남는다.
            if (!string.Equals(previousName, _pcName.Current, StringComparison.Ordinal))
            {
                Mobile.Feed.Touch();
                Mobile.PeerSync.Touch();
            }
            Mobile.Feed.Retain(MobileFeedProviders(settings));
            Mobile.Apply(settings);
        }
        catch (Exception ex)
        {
            // 휴대폰 연동 실패가 설정 저장·사용량 표시를 막지 않게 한다.
#if DEBUG
            Debug.WriteLine($"[MainViewModel] mobile apply failed: {ex}");
#endif
            GC.KeepAlive(ex);
        }
    }

    public async Task StartAsync()
    {
        // 이전 자동 적용이 실제로 반영됐다면 루프 방지 표식을 먼저 정리한다.
        ClearCompletedAutoUpdateMarker();

        // 업데이트 확인은 사용량 갱신과 독립적으로 진행한다. RefreshAsync() 뒤에 붙여 두면 모든 공급자와
        // 날씨 조회가 끝날 때까지 확인이 시작조차 못 하고, 그 사이 실패하면 24시간 동안 재시도가 없었다.
        _ = RunStartupUpdateCheckAsync();

        ApplyMobileSettings(_settingsService.Load());

        await RefreshAsync();
        _timer.Start();
        _countdownTimer.Start();
        _updateTimer.Start();
    }

    [RelayCommand]
    public async Task ManualCheckForUpdateAsync()
    {
        if (IsUpdating) return;

        // 앞서 찾아 둔 업데이트가 있어도 다시 확인한다(#300). 캐시는 시작 시·24시간마다만 새로 고쳐서, 그 사이 나온
        // 새 버전을 두고 옛 버전 대화상자를 열면 중간 버전을 설치하고 재시작 직후 또 업데이트하게 된다.
        UpdateCheckLabel = Loc.CheckingUpdate;

        UpdateService.UpdateInfo? result;
        try
        {
            result = await _updater.CheckForUpdateAsync();
        }
        catch (UpdateCheckException uex)
        {
            RecordUpdateCheck(() => DescribeUpdateCheckError(uex));
            if (await TryShowCachedUpdateDialogAsync()) return;
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                UpdateCheckLabel = DescribeUpdateCheckError(uex);

                if (uex.Kind is UpdateCheckErrorKind.RateLimit
                               or UpdateCheckErrorKind.Timeout
                               or UpdateCheckErrorKind.ApiError)
                {
                    var choice = DarkMessageBox.Show(
                        Loc.UpdateCheckFailed,
                        Loc.UpdateCheckApiErrorDialogPrompt,
                        Loc.OpenReleasesPage,
                        Loc.Later);

                    if (choice == DarkMessageBoxResult.Confirm)
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                            UpdateService.ReleasePage) { UseShellExecute = true });
                        UpdateCheckLabel = "";
                    }
                }
                else
                {
                    await Task.Delay(5000);
                    UpdateCheckLabel = "";
                }
            });
            return;
        }
        catch (Exception ex)
        {
            // 분류되지 않은 예외 — 메시지 일부라도 노출
            var detail = Truncate(ex.Message);
            RecordUpdateCheck(() => $"{Loc.UpdateCheckFailed}: {detail}");
            if (await TryShowCachedUpdateDialogAsync()) return;
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                UpdateCheckLabel = $"{Loc.UpdateCheckFailed}: {detail}";
                await Task.Delay(5000);
                UpdateCheckLabel = "";
            });
            return;
        }

        if (result is null)
        {
            RecordUpdateCheck(() => Loc.AlreadyUpToDate);
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                UpdateAvailable = false;
                UpdateCheckLabel = Loc.AlreadyUpToDate;
                await Task.Delay(3000);
                UpdateCheckLabel = "";
            });
            return;
        }

        // 사용자가 직접 확인을 요청했으므로, 이전에 건너뛴 버전이라도 다시 제시한다.
        var manualVersion = result.version.ToString(3);
        _settingsService.Update(stored =>
        {
            if (stored.SkippedVersion != manualVersion) return null;
            stored.SkippedVersion = "";
            return stored;
        });

        await ApplyCheckResultAsync(result, showDialog: true);
    }

    /// <summary>
    /// 시작 직후 1회 업데이트 확인. Windows 시작 프로그램으로 부팅 직후 실행되면 네트워크 스택이 아직
    /// 준비되지 않아 첫 요청이 실패하는 일이 잦다 — 여기서 조용히 포기하면 다음 기회가 24시간 뒤가
    /// 되므로, 도달 불가/타임아웃에 한해 백오프 재시도한다.
    /// </summary>
    private async Task RunStartupUpdateCheckAsync()
    {
        await Task.Delay(AppConstants.StartupUpdateCheckDelayMs);

        var retryDelays = AppConstants.StartupUpdateCheckRetryDelaysMs;
        for (int attempt = 0; attempt <= retryDelays.Length; attempt++)
        {
            if (IsUpdating) return;

            UpdateService.UpdateInfo? result;
            try
            {
                result = await _updater.CheckForUpdateAsync();
            }
            catch (UpdateCheckException uex)
            {
                RecordUpdateCheck(() => DescribeUpdateCheckError(uex));

                // rate limit / API 오류는 즉시 재시도해도 같은 응답이다 — 24시간 타이머에 맡긴다.
                bool retryable = uex.Kind is UpdateCheckErrorKind.Network or UpdateCheckErrorKind.Timeout;
                if (!retryable || attempt == retryDelays.Length) return;

                await Task.Delay(retryDelays[attempt]);
                continue;
            }
            catch (Exception ex)
            {
                var detail = Truncate(ex.Message);
                RecordUpdateCheck(() => $"{Loc.UpdateCheckFailed}: {detail}");
                return;
            }

            // 시작 시점은 앱을 재시작해도 사용자의 작업을 끊지 않는 유일한 타이밍이라 모달을 띄운다.
            await ApplyCheckResultAsync(result, showDialog: true);
            return;
        }
    }

    private async Task CheckForUpdateAsync()
    {
        if (IsUpdating) return;

        UpdateService.UpdateInfo? result;
        try
        {
            result = await _updater.CheckForUpdateAsync();
        }
        catch (UpdateCheckException uex)
        {
            RecordUpdateCheck(() => DescribeUpdateCheckError(uex));
            return;
        }
        catch (Exception ex)
        {
            var detail = Truncate(ex.Message);
            RecordUpdateCheck(() => $"{Loc.UpdateCheckFailed}: {detail}");
            return;
        }

        // 주기 확인은 바로 모달을 띄우지 않는다 (v1.33.8): 작업 중인 화면을 갑자기 가로채지 않도록 캐시와
        // 푸터 라벨만 갱신한다. 대신 사용자가 자리를 비우면(입력 없이 IdleUpdateMinutes) 카운트다운 대화상자를 띄운다(#89) —
        // 며칠씩 켜 두는 PC 는 다음 실행까지 업데이트가 미뤄졌다. 사용자가 버전을 클릭하거나 다음 시작 때도 그대로 열린다.
        await ApplyCheckResultAsync(result, showDialog: false);
        if (result is not null && _settingsService.Load().SkippedVersion != result.version.ToString(3))
        {
            _idleUpdateOfferArmed = true;
            _idleUpdateTimer.Start();
        }
    }

    /// <summary>
    /// Input : 마지막 입력 뒤 지난 시간, 주기 확인이 제안을 걸어 뒀는지, 자동 설치 카운트다운(초, 0 = 자동 설치 안 함),
    ///         대화상자가 열려 있는지, 받는 중인지
    /// Output: 지금 업데이트 대화상자를 띄울지
    /// 핵심 로직: 자동 설치가 꺼졌거나 직전 자동 적용이 실패한 버전(카운트다운 0)은 띄우지 않는다 — 자리에 없는 사람에게
    ///           누를 사람 없는 모달만 남는다. 입력이 IdleUpdateMinutes 이상 없을 때만 — 작업 중인 화면은 가로채지 않는다.
    /// </summary>
    internal static bool ShouldOfferUpdateWhileIdle(
        TimeSpan userIdle, bool armed, int countdownSeconds, bool dialogOpen, bool isUpdating) =>
        armed && countdownSeconds > 0 && !dialogOpen && !isUpdating
        && userIdle >= TimeSpan.FromMinutes(AppConstants.IdleUpdateMinutes);

    private async Task OfferUpdateIfIdleAsync()
    {
        var update = _availableUpdate;
        if (update is null || !_idleUpdateOfferArmed)
        {
            _idleUpdateTimer.Stop();
            return;
        }

        var (seconds, _) = ResolveAutoUpdatePlan(
            autoRetryExhausted: _settingsService.Load().AutoUpdateAttemptedVersion == update.version.ToString(3),
            autoUpdateEnabled: AutoUpdateEnabled,
            countdownSeconds: AutoUpdateCountdownSeconds);
        if (seconds <= 0 || _settingsService.Load().SkippedVersion == update.version.ToString(3))
        {
            // 지금은 자동 설치를 하지 않는 상태다 — 다음 주기 확인이 다시 건다.
            _idleUpdateOfferArmed = false;
            _idleUpdateTimer.Stop();
            return;
        }

        if (!ShouldOfferUpdateWhileIdle(UserIdle.Current(), _idleUpdateOfferArmed, seconds, _isUpdateDialogOpen, IsUpdating))
            return;

        _idleUpdateTimer.Stop();
        await OnUiThreadAsync(() =>
        {
            if (!UpdateAvailable) return; // 그 사이 건너뛰기·최신 확인
            UpdateCheckLabel = UpdateLabel;
            ShowUpdateDialogWithCountdown(update);
        });
    }

    /// <summary>확인 결과를 캐시·라벨·툴팁에 반영하고, 필요하면 카운트다운 모달을 띄운다.</summary>
    private async Task ApplyCheckResultAsync(UpdateService.UpdateInfo? result, bool showDialog)
    {
        if (result is null)
        {
            RecordUpdateCheck(() => Loc.AlreadyUpToDate);
            await OnUiThreadAsync(() => UpdateAvailable = false);
            return;
        }

        var versionStr = StoreAvailableUpdate(result);
        RecordUpdateCheck(() => Loc.UpdateAvailable($"v{versionStr}"));

        if (_settingsService.Load().SkippedVersion == versionStr) return;

        await OnUiThreadAsync(() =>
        {
            UpdateLabel = Loc.UpdateAvailable($"v{versionStr}");
            UpdateAvailable = true;
            // UpdateLabel 은 어떤 XAML 에도 바인딩돼 있지 않다 — 확인 결과가 화면에 전혀 드러나지 않던
            // 원인이라, 푸터에 실제로 보이는 UpdateCheckLabel 에도 같은 문구를 남긴다.
            UpdateCheckLabel = UpdateLabel;

            if (showDialog)
                ShowUpdateDialogWithCountdown(result);
        });
    }

    private static string DescribeUpdateCheckError(UpdateCheckException uex) => uex.Kind switch
    {
        UpdateCheckErrorKind.RateLimit => Loc.UpdateCheckRateLimited(uex.RetryAtLocal ?? ""),
        UpdateCheckErrorKind.Network   => Loc.UpdateCheckNetworkError,
        UpdateCheckErrorKind.Timeout   => Loc.UpdateCheckTimeout,
        UpdateCheckErrorKind.ApiError  => Loc.UpdateCheckApiError(uex.StatusCode ?? 0),
        _ => Loc.UpdateCheckFailed
    };

    private static string Truncate(string text, int max = 80) =>
        text.Length > max ? text[..max] + "…" : text;

    /// <summary>확인 시각과 결과를 기록해 푸터 버전 툴팁에 노출한다.</summary>
    private void RecordUpdateCheck(Func<string> status)
    {
        _lastUpdateCheckAt = DateTime.Now;
        _lastUpdateCheckStatus = status;
        _ = OnUiThreadAsync(() => OnPropertyChanged(nameof(UpdateCheckTooltip)));
    }

    /// <summary>
    /// UI 스레드로 마샬링한다. 시작 시 확인은 대기·재시도까지 최대 수 분간 살아 있어서, 그 사이 사용자가
    /// 앱을 종료하면 <c>Application.Current</c> 가 사라진 뒤 접근하게 된다 — 그때는 조용히 건너뛴다.
    /// </summary>
    private static async Task OnUiThreadAsync(Action action)
    {
        var app = System.Windows.Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;

        try
        {
            await app.Dispatcher.InvokeAsync(action);
        }
        catch (TaskCanceledException)
        {
            // 대기 중 디스패처가 종료됨 — 종료 경로이므로 무시한다.
        }
    }

    private string StoreAvailableUpdate(UpdateService.UpdateInfo info)
    {
        _availableUpdate = info;
        return info.version.ToString(3);
    }

    /// <summary>
    /// 확인이 실패했을 때 앞서 찾아 둔 업데이트가 있으면 그 대화상자를 연다. 오래된 캐시일 수 있지만 설치는 받기 직전에
    /// 다시 확인하므로(#300) 그 사이 나온 새 버전을 놓치지 않는다. 열었으면 true(대화상자가 닫힌 뒤 돌아온다).
    /// </summary>
    private async Task<bool> TryShowCachedUpdateDialogAsync()
    {
        var shown = false;
        await OnUiThreadAsync(() =>
        {
            var cached = _availableUpdate;
            if (!UpdateAvailable || cached is null) return;

            shown = true;
            UpdateCheckLabel = UpdateLabel;
            ShowUpdateDialogWithCountdown(cached);
        });
        return shown;
    }

    /// <summary>
    /// 무인 설치(카운트다운)를 허용할지 결정한다. 정책 자체를 검증할 수 있도록 순수 함수로 분리했다.
    /// </summary>
    /// <param name="autoRetryExhausted">이 버전을 이미 자동으로 적용하려다 실패한 적이 있는지.</param>
    /// <returns>카운트다운 초(0 이면 수동 실행만) 와 모달에 띄울 안내 문구(없으면 null).</returns>
    internal static (int seconds, string? notice) ResolveAutoUpdatePlan(
        bool autoRetryExhausted, bool autoUpdateEnabled, int countdownSeconds)
    {
        // 서명 없는 릴리스는 UpdateService.SelectUpdate 가 아예 고르지 않으므로(#290) 여기까지 오는 업데이트는 모두 검증할 수 있다.
        // 사용자가 자동 설치를 껐다면 그대로 따른다. 본인이 고른 동작이므로 별도 안내는 띄우지 않는다.
        if (!autoUpdateEnabled) return (0, null);

        // 자동 적용이 끝내 반영되지 않은 버전이면 자동 재시도 대신 수동 실행을 요구한다 —
        // 그렇지 않으면 매 실행마다 다운로드 → 재시작을 반복하는 루프가 된다.
        if (autoRetryExhausted) return (0, Loc.AutoUpdateRetryManual);

        return (ClampAutoUpdateCountdown(countdownSeconds), null);
    }

    /// <summary>설정값을 허용 범위로 잘라낸다. 0 이하(미설정·구버전 설정 파일)는 기본값으로 본다.</summary>
    internal static int ClampAutoUpdateCountdown(int seconds) => Math.Clamp(
        seconds <= 0 ? AppConstants.DefaultAutoUpdateCountdownSeconds : seconds,
        AppConstants.MinAutoUpdateCountdownSeconds,
        AppConstants.MaxAutoUpdateCountdownSeconds);

    /// <summary>업데이트 모달을 연다. 카운트다운 허용 여부는 <see cref="ResolveAutoUpdatePlan"/> 가 정한다.</summary>
    private void ShowUpdateDialogWithCountdown(UpdateService.UpdateInfo update)
    {
        var (seconds, notice) = ResolveAutoUpdatePlan(
            autoRetryExhausted: _settingsService.Load().AutoUpdateAttemptedVersion == update.version.ToString(3),
            autoUpdateEnabled: AutoUpdateEnabled,
            countdownSeconds: AutoUpdateCountdownSeconds);

        ShowUpdateDialog(update, autoUpdateSeconds: seconds, notice: notice);
    }

    /// <summary>
    /// 업데이트 대화상자를 연다. 설치할 버전은 이 대화상자가 가진 <paramref name="offered"/> 에서 출발한다 — 공용 캐시를 그때그때 읽으면
    /// 대화상자가 열린 동안 주기 확인이 캐시를 바꿨을 때 화면의 버전과 실제로 받는 버전이 어긋났다(#300).
    /// </summary>
    private void ShowUpdateDialog(UpdateService.UpdateInfo offered, int autoUpdateSeconds, string? notice)
    {
        if (_isUpdateDialogOpen) return;

        try
        {
            _isUpdateDialogOpen = true;
            // 어느 경로로든 대화상자를 보였으면 유휴 제안은 내린다 — 닫은 사람에게 같은 확인 결과로 또 띄우지 않는다.
            _idleUpdateOfferArmed = false;
            // 받기 직전 재확인으로 더 새 버전으로 바뀌면 이 값도 따라 바뀐다. 설치가 실패해 버튼이 다시 열리면
            // '건너뛰기'와 재시도는 화면에 보이는 그 버전을 대상으로 한다.
            var current = offered;
            var dialog = new Views.UpdateDialog(
                $"v{offered.version.ToString(3)}",
                offered.releaseNotes,
                onSkip: () => SkipVersion(current.version.ToString(3)),
                autoUpdateSeconds: autoUpdateSeconds);

            if (!string.IsNullOrEmpty(notice))
                dialog.ShowError(notice);

            dialog.OnUpdateRequested += () =>
            {
                var automatic = dialog.StartedAutomatically;
                var requested = current;
                var cancel = dialog.DownloadCancellation;

                _ = Task.Run(async () =>
                {
                    string? tempPath = null;
                    try
                    {
                        IsUpdating = true;
                        void Progress(int pc, string status)
                        {
                            dialog.UpdateProgress(pc, status);
                            System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            {
                                UpdateProgress = pc;
                                UpdateStatusText = status;
                            });
                        }

                        // 찾아 둔 뒤 새 버전이 또 나왔으면 그걸 받는다 — 그대로 받으면 중간 버전을 설치하고 재시작 직후
                        // 한 번 더 업데이트하게 된다(#300). 다시 확인이 실패하면 찾아 둔 버전으로 진행한다.
                        Progress(0, Loc.CheckingUpdate);
                        var target = await UpdateService.ResolveInstallTargetAsync(requested, _updater.CheckForUpdateAsync);
                        if (target.version != requested.version)
                        {
                            current = target;
                            dialog.ChangeVersion($"v{target.version.ToString(3)}", target.releaseNotes);
                            await ApplyCheckResultAsync(target, showDialog: false);
                        }

                        // 카운트다운 만료로 시작된 자동 적용만, 실제로 받는 버전으로 기록한다. 사용자가 직접 누른 경우는
                        // 실패해도 루프가 아니므로 표식을 남기지 않는다.
                        if (automatic) RecordAutoUpdateAttempt(target.version.ToString(3));

                        // 서명이 맞지 않으면 서비스가 받은 파일을 지우고 거부한다 — 사용자가 직접 누른 경우도 같다(#290).
                        tempPath = await _updater.DownloadAndPrepareUpdateAsync(
                            target.downloadUrl, target.signatureUrl, target.version, onProgress: Progress, cancel);

                        // 교체 스크립트를 띄운 뒤로는 멈출 수 없다 — 그 직전에 마지막으로 취소를 본다(#89).
                        cancel.ThrowIfCancellationRequested();
                        dialog.BeginApplying(Loc.UpdateRestarting);
                        await Task.Delay(500);
                        _updater.ApplyPreparedUpdate(tempPath);
                    }
                    catch (OperationCanceledException) when (cancel.IsCancellationRequested)
                    {
                        // 사용자가 받기를 멈췄다(취소 버튼·창 닫기). 실패가 아니므로 자동 시도 표식도 지운다 — 남겨 두면 다음 실행에서
                        // "지난 자동 업데이트가 완료되지 않았다" 며 카운트다운 없이 뜬다. 다음 기회(시작·유휴)에 다시 제안한다.
                        IsUpdating = false;
                        DeleteQuietly(tempPath);
                        if (automatic) ClearAutoUpdateAttempt(current.version.ToString(3));
                        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                        {
                            UpdateProgress = 0;
                            UpdateStatusText = "";
                        });
                        dialog.ShowError(Loc.UpdateCancelled);
                    }
                    catch (Exception ex)
                    {
                        IsUpdating = false;
                        dialog.ShowError(UpdateService.DescribeInstallFailure(ex));
                    }
                });
            };

            // Owner 를 지정하지 않는다 (v1.33.8 회귀 수정):
            // UsagePopup 은 Topmost + Deactivated 시 스스로 Hide 되는데, 이 모달을 팝업의
            // Owner 로 지정하면 팝업이 숨는 순간 "소유된" 모달까지 함께 숨겨진다. 그러면 모달은
            // 보이지 않는데 ShowDialog() 는 계속 블로킹되어 _isUpdateDialogOpen 이 영구 고착되고,
            // 이후 버전 클릭이 전부 무반응이 된다. UpdateDialog 는 Topmost=True + CenterScreen 이라
            // Owner 없이도 항상 화면 최상단 중앙에 독립적으로 표시된다.
            dialog.ShowDialog();
        }
        catch (Exception ex)
        {
            // 모달 표시 실패 — 조용히 삼키지 말고 버전 옆에 원인을 노출한다.
            System.Diagnostics.Debug.WriteLine($"[UpdateDialog] show error: {ex.Message}");
            var detail = ex.Message.Length > 80 ? ex.Message[..80] + "…" : ex.Message;
            UpdateCheckLabel = $"{Loc.UpdateCheckFailed}: {detail}";
        }
        finally
        {
            _isUpdateDialogOpen = false;
        }
    }

    public void SkipVersion(string version)
    {
        _settingsService.Update(settings =>
        {
            settings.SkippedVersion = version;
            return settings;
        });
        UpdateAvailable = false;
        UpdateCheckLabel = "";
    }

    /// <summary>자동(카운트다운) 적용을 시도한 버전을 기록해 다음 실행의 무한 재시도를 막는다.</summary>
    private void RecordAutoUpdateAttempt(string version)
    {
        _settingsService.Update(settings =>
        {
            if (settings.AutoUpdateAttemptedVersion == version) return null;
            settings.AutoUpdateAttemptedVersion = version;
            return settings;
        });
    }

    /// <summary>사용자가 자동 받기를 취소했으면(#89) 그 버전의 자동 시도 표식을 지운다 — 취소는 적용 실패가 아니다.</summary>
    private void ClearAutoUpdateAttempt(string version)
    {
        _settingsService.Update(settings =>
        {
            if (settings.AutoUpdateAttemptedVersion != version) return null;
            settings.AutoUpdateAttemptedVersion = "";
            return settings;
        });
    }

    private static void DeleteQuietly(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try { System.IO.File.Delete(path); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { GC.KeepAlive(ex); }
    }

    /// <summary>
    /// 자동 적용이 실제로 반영됐으면(현재 버전 >= 기록된 시도 버전) 루프 방지 표식을 지운다.
    /// 남겨 두면 이후 새 버전과 비교가 어긋나 자동 적용이 영구히 비활성화된다.
    /// </summary>
    private void ClearCompletedAutoUpdateMarker()
    {
        _settingsService.Update(settings =>
        {
            var attempted = settings.AutoUpdateAttemptedVersion;
            if (string.IsNullOrEmpty(attempted)) return null;

            // 파싱 불가한 값은 잔재로 보고 정리한다.
            if (Version.TryParse(attempted, out var attemptedVersion) &&
                attemptedVersion > UpdateService.CurrentVersion)
                return null;

            settings.AutoUpdateAttemptedVersion = "";
            return settings;
        });
    }

    [RelayCommand]
    public void ExportCsv()
    {
        var filePath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            $"claude-usage-{DateTime.Now:yyyyMMdd}.csv");
        _history.ExportCsv(filePath);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{filePath}\"") { UseShellExecute = true });
    }

    /// <summary>
    /// 로그인 만료·토큰 없음 상태에서 새 콘솔 창으로 <c>claude auth login</c> 을 띄운다(#180).
    /// 로그인이 끝나 자격 파일이 바뀌면 <see cref="OnCredentialsChanged"/> 가 새로고침을 이어받는다.
    /// </summary>
    // CLI 탐색은 PATH 의 네트워크 경로에서 오래 걸릴 수 있어 스레드풀에서 하고, 분기는 클릭 시점의 결과로 정한다.
    // 비동기 명령은 실행 중 다시 눌리지 않으므로 연타해도 창이 여러 개 뜨지 않는다.
    [RelayCommand]
    public async Task LaunchClaudeLoginAsync()
    {
        var cliPath = await Task.Run(ClaudeLoginLauncher.FindCli);
        ClaudeVm.IsCliInstalled = cliPath is not null;
        if (!ClaudeLoginLauncher.TryLaunch(cliPath, out var error))
        {
            ClaudeVm.LoginLaunchError = Loc.ClaudeLoginLaunchFailed(error ?? "");
            return;
        }
        ClaudeVm.LoginLaunchError = "";
        WatchForClaudeLogin();
        // 창이 뜨기까지 1~2초 걸려 다시 누르기 쉽다 — 그동안 명령을 붙잡아 창이 여러 개 뜨지 않게 한다
        // (설치 분기 두 개가 동시에 돌면 같은 다운로드 파일을 다퉈 한쪽이 실패한다).
        await Task.Delay(TimeSpan.FromSeconds(3));
    }

    /// <summary>
    /// 터미널을 띄운 뒤 로그인이 끝나 자격 파일이 바뀌면 다음 폴링을 기다리지 않고 바로 새로고침한다(최대 15분).
    /// 앱 시작 때 ~/.claude 가 없던 PC(설치 후 로그인 대상)는 파일 감시자가 없어 CredentialsChanged 가 오지 않고,
    /// 감시자가 있어도 트레이 공급자가 Claude 가 아니면 즉시 새로고침하지 않기 때문이다.
    /// </summary>
    private void WatchForClaudeLogin()
    {
        CancelClaudeLoginWatch();
        var cts = new CancellationTokenSource(TimeSpan.FromMinutes(15));
        var token = cts.Token;
        var before = _credentials.GetLastWriteTimeUtc();
        Interlocked.Exchange(ref _claudeLoginWatchCts, cts)?.Dispose();
        _ = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), token);
                    if (_credentials.GetLastWriteTimeUtc() == before) continue;
                    // 감시자가 있으면 OnCredentialsChanged 가 디바운스 뒤 먼저 새로고침하고 이 감시를 취소한다 —
                    // 그 여유를 두고 기다려 같은 변경으로 두 번 새로고침하지 않게 한다(쓰는 도중에 읽지 않는 효과도 있다).
                    await Task.Delay(TimeSpan.FromSeconds(2), token);
                    await RefreshAsync();
                    return;
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
            {
                // 감시자가 새로고침을 맡음·시간 초과·새 로그인 시도·종료 — 정기 폴링이 이어받는다.
            }
        });
    }

    // 감시 취소·정리는 이 한 곳으로 — 타이머 스레드(OnCredentialsChanged)와 UI 스레드가 겹쳐도 한쪽만 정리하게 한다.
    private void CancelClaudeLoginWatch()
    {
        var cts = Interlocked.Exchange(ref _claudeLoginWatchCts, null);
        if (cts is null) return;
        cts.Cancel();
        cts.Dispose();
    }

    /// <summary>
    /// 재로그인 필요 여부를 기록하고, 필요한 동안은 새로고침마다 CLI 설치 여부를 다시 확인한다 —
    /// 버튼 문구("터미널에서 로그인" / "설치 후 로그인")가 설치 직후에도 맞게 바뀌도록.
    /// </summary>
    private void SetClaudeNeedsLogin(bool needsLogin)
    {
        ClaudeVm.NeedsLogin = needsLogin;
        if (needsLogin) RefreshClaudeCliInstalled();
    }

    // PATH 에 응답 없는 네트워크 경로가 있으면 File.Exists 가 오래 걸릴 수 있어 UI 스레드 밖에서 찾는다.
    // 그런 탐색이 폴링 간격보다 오래 막혀도 새로고침마다 탐색이 쌓이지 않도록, 진행 중이면 새로 시작하지 않는다.
    private void RefreshClaudeCliInstalled()
    {
        if (Interlocked.CompareExchange(ref _claudeCliProbeRunning, 1, 0) != 0) return;
        _ = Task.Run(() =>
        {
            try
            {
                var installed = ClaudeLoginLauncher.FindCli() is not null;
                System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => ClaudeVm.IsCliInstalled = installed);
            }
            finally
            {
                Interlocked.Exchange(ref _claudeCliProbeRunning, 0);
            }
        });
    }

    [RelayCommand]
    public async Task<NotificationTestResult> SendTestNotificationAsync()
    {
        return await _notifier.ShowTestAlertAsync(NtfyTopicEffective);
    }

    public async Task<string?> SendTestWeatherNotificationAsync()
    {
        if (!WeatherLatitude.HasValue || !WeatherLongitude.HasValue)
            return Loc.TestWeatherNoLocation;

        var location = new Models.WeatherLocation(
            WeatherLocationName, WeatherCountryCode, null,
            WeatherLatitude.Value, WeatherLongitude.Value, WeatherTimezone);

        WeatherReport report;
        try
        {
            report = await _weather.GetForecastAsync(location, WeatherForecastSource, WeatherForecastModel);
        }
        catch
        {
            return Loc.TestWeatherNoData;
        }

        if (report.Current == null)
            return Loc.TestWeatherNoData;

        var loc = report.Current.Location;
        var condLabel = GetWeatherConditionLabel(report.Current.ConditionKey);
        var ntfyTopic = NtfySendFromThisPc ? NtfyTopic : "";

        var title = Loc.WeatherForecastTitle;
        var ntfyBody = $"{loc.Name}: {condLabel}";
        if (report.Daily.Count > 0)
        {
            var today = report.Daily[0];
            if (today.MinTemperatureC.HasValue && today.MaxTemperatureC.HasValue)
                ntfyBody += $"\n{Loc.WeatherDailyTemp(today.MinTemperatureC.Value, today.MaxTemperatureC.Value)}";
        }
        ntfyBody += $"\n{Loc.WeatherCurrentTemp(report.Current.TemperatureC)}";
        if (report.Current.ApparentTemperatureC.HasValue)
            ntfyBody += $" ({Loc.WeatherFeelsLike(report.Current.ApparentTemperatureC.Value)})";
        if (report.Daily.Count > 0 && report.Daily[0].PrecipitationProbabilityMax is int precip)
            ntfyBody += $"\n{Loc.WeatherRainProbability(precip)}";

        var clickUrl = WeatherAlertService.BuildWeatherClickUrlPublic(loc);

        _notifier.ShowWeatherAlert(title, ntfyBody, ntfyTopic,
            WeatherPriority.Forecast, ntfyMessage: ntfyBody, tags: ["sunny"], clickUrl: clickUrl);

        return null;
    }

    private readonly CoalescedRefresh _refresh;

    /// <summary>
    /// 모든 공급자를 새로 읽는다. 이미 도는 중이면 따로 돌리지 않고 그게 끝난 뒤 한 번 더 돈다(#314) —
    /// 돌아오는 것은 그 마지막 실행이 끝났을 때다.
    /// </summary>
    public Task RefreshAsync() => _refresh.RunAsync();

    /// <summary>
    /// 사용자가 누른 새로고침(팝업 버튼·트레이 메뉴). 403 권한 오류 뒤의 쿨다운은 건너뛰고 바로 한 번 묻는다(#372) —
    /// 구독 결제·조직 설정을 고친 직후 누르는 버튼이라, 쿨다운이 끝날 때까지 옛 값이 남아 있으면 안 된다.
    /// 429 의 Retry-After 는 서버가 정한 값이라 그대로 지킨다.
    /// </summary>
    public Task RefreshNowAsync()
    {
        if (IsPermissionDeniedError(_api.LastError))
            _apiRetryAfter = DateTimeOffset.MinValue;
        return RefreshAsync();
    }

    private static bool IsPermissionDeniedError(string? lastError) =>
        lastError != null && lastError.Contains("HTTP 403") && lastError.Contains("permission_error");

    private async Task RefreshOnceAsync()
    {
        _secondsUntilRefresh = PollingIntervalMinutes > 0 ? PollingIntervalMinutes * 60 : 120;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => IsLoading = true);

        try
        {
            // 병렬로 모든 공급자 데이터 갱신
            var tasks = new List<Task>
            {
                RefreshClaudeAsync(),
                RefreshCodexInternalAsync(),
                RefreshOpenCodeInternalAsync(),
                RefreshAntigravityInternalAsync(),
                RefreshHmsAsync(),
                RefreshConsoleCreditsAsync()
            };

            if (WeatherEnabled)
                tasks.Add(RefreshWeatherInternalAsync());

            await Task.WhenAll(tasks);

            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                // 공통 정보 업데이트
                UpdateOverallStatus();
                
                LastUpdatedLabel = (ClaudeVm.HasError || CodexHasError || OpenCodeHasError)
                    ? $"⚠ {DateTime.Now:HH:mm:ss}"
                    : Loc.UpdatedAt(DateTime.Now.ToString("HH:mm:ss"));
                IsLoading = false;
            });
        }
        catch (Exception ex)
        {
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                HasError = true;
                ErrorMessage = ex.Message;
                StatusText = "Error";
                IsLoading = false;
            });
        }
    }

    private int _lastOpenCodeRequestCount = 0;
    private long _lastOpenCodeInputTokens = 0;
    private long _lastOpenCodeOutputTokens = 0;
    private bool _openCodeHasPeriodUsage = false;

    private void UpdateOverallStatus()
    {
        // FocusedProvider가 비활성 공급자를 가리키면 자동 폴백 (사용자가 표시 OFF 했는데 그 공급자가 focus였던 경우)
        EnsureValidFocusedProvider();

        // 1. 각 공급자 활성 상태 판단 (데이터가 있거나 에러가 있는 경우 활성으로 간주, 단 설정에 따라 숨김)
        var settings = _settingsService.Load();
        var hideInactive = settings.HideInactiveProviders;

        ClaudeVm.IsActive = IsClaudeSectionActive(
            IsClaudeEnabled, hideInactive, TodayInputTokens + TodayOutputTokens,
            ClaudeVm.ShortPercent, ClaudeVm.HasQuotaData, ClaudeVm.IsSubscribed, ClaudeVm.HasError);
        IsCodexActive = IsCodexSectionActive(
            IsCodexEnabled, hideInactive, _codexHasTokenData, CodexPercent, CodexLongPercent,
            HasLiveCodexQuota(), _isCodexSubscribed, CodexHasError);
        IsOpenCodeActive = IsOpenCodeSectionActive(
            IsOpenCodeEnabled, hideInactive, _lastOpenCodeRequestCount, _openCodeHasPeriodUsage,
            OpenCodeVm.HasWebQuota, OpenCodeVm.HasStaleSyncedQuota, OpenCodeHasError);

        ClaudeVm.IsUsageEmpty = TodayInputTokens + TodayOutputTokens == 0;
        IsCodexUsageEmpty = !_codexHasTokenData;
        IsOpenCodeUsageEmpty = _lastOpenCodeRequestCount == 0;

        // 2. 트레이 표시 기준 결정 (자동 모드 로직 개선)
        if (TrayDisplayMode == UsageProviderKind.Auto)
        {
            // 최근 사용량이 있는 공급자를 우선순위에 따라 선택 (OpenCode -> Codex -> Antigravity -> Claude)
            // 단, 사용자가 활성화(Enabled)한 공급자만 선택 대상
            if (IsOpenCodeEnabled && _lastOpenCodeRequestCount > 0)
                EffectiveTrayProvider = UsageProviderKind.OpenCode;
            else if (IsCodexEnabled && CodexPercent > 0 && !CodexHasError)
                EffectiveTrayProvider = UsageProviderKind.Codex;
            else if (IsAntigravityEnabled && AntigravityHasData && HasRecentAntigravityUsage(AntigravityModels))
                EffectiveTrayProvider = UsageProviderKind.Antigravity;
            else if (IsClaudeEnabled && TodayInputTokens + TodayOutputTokens > 0)
                EffectiveTrayProvider = UsageProviderKind.Claude;
            else
            {
                // 오늘 사용량이 없거나 모두 비활성인 경우 fallback
                // 현재 수동 선택된 공급자가 활성 상태면 그것을, 아니면 활성된 것 중 첫 번째(우선순위 역순)
                if (SelectedProvider == UsageProviderKind.Claude && IsClaudeEnabled) EffectiveTrayProvider = UsageProviderKind.Claude;
                else if (SelectedProvider == UsageProviderKind.Codex && IsCodexEnabled) EffectiveTrayProvider = UsageProviderKind.Codex;
                else if (SelectedProvider == UsageProviderKind.OpenCode && IsOpenCodeEnabled) EffectiveTrayProvider = UsageProviderKind.OpenCode;
                else if (IsClaudeEnabled)   EffectiveTrayProvider = UsageProviderKind.Claude;
                else if (IsCodexEnabled)    EffectiveTrayProvider = UsageProviderKind.Codex;
                else if (IsOpenCodeEnabled) EffectiveTrayProvider = UsageProviderKind.OpenCode;
                else if (IsAntigravityEnabled) EffectiveTrayProvider = UsageProviderKind.Antigravity;
                else EffectiveTrayProvider = UsageProviderKind.Claude; // All disabled fallback
            }
        }
        else
        {
            EffectiveTrayProvider = TrayDisplayMode;
        }

        // 3. 트레이 표시 비율 계산
        TrayUsagePercent = EffectiveTrayProvider switch
        {
            UsageProviderKind.Claude => ClaudeVm.ShortPercent,
            UsageProviderKind.Codex => CodexPercent,
            UsageProviderKind.OpenCode => OpenCodePercent,
            // 가장 많이 소진된 창 — 창마다 한도가 따로 걸리므로 평균을 쓰면 급한 제약이 가려진다.
            UsageProviderKind.Antigravity => AntigravityHasData ? AntigravityPercent : 0,
            _ => ClaudeVm.ShortPercent
        };

        if (ClaudeVm.HasError && CodexHasError && OpenCodeHasError)
        {
            StatusText = "All Providers Error";
            HasError = true;
        }
        else if (ClaudeVm.HasError || CodexHasError || OpenCodeHasError)
        {
            StatusText = "Partial Error";
            HasError = false;
        }
        else if (IsExtraOnlyMode)
        {
            StatusText = Loc.ExtraUsageExhausted;
        }
        else
        {
            // 현재 트레이 기준을 에이전트별 특성에 맞게 표시
            StatusText = EffectiveTrayProvider switch
            {
                UsageProviderKind.Codex     => Loc.TrayStatusCodex(CodexPercent, CodexDataSource),
                UsageProviderKind.OpenCode  => Loc.TrayStatusOpenCode(_lastOpenCodeRequestCount, _lastOpenCodeInputTokens, _lastOpenCodeOutputTokens),
                UsageProviderKind.Antigravity => Loc.TrayStatusAntigravity(AntigravityPercent, AntigravityHasData),
                // 미조회 상태에서 "Claude 0%" 라고 쓰면 여유가 100% 라는 뜻으로 읽힌다
                _ => ClaudeVm.HasQuotaData
                        ? Loc.TrayStatusClaude(ClaudeVm.ShortPercent)
                        : $"Claude {Loc.QuotaUnknownMark}"
            };
        }
    }

    /// <summary>
    /// 자동 트레이 모드에서 Antigravity 를 "지금 쓰는 중" 으로 볼 근거 — 5시간 창 사용률이 0 보다 큰가.
    /// 트레이 게이지 값(<see cref="AntigravityPercent"/>)은 주간 창까지 포함한 최대 소진율이라 한 번 쓰면 일주일 내내
    /// 0 보다 크다. 그걸 근거로 삼으면 오늘 아직 Claude 를 쓰지 않은 아침마다 트레이가 Antigravity 로 넘어간다.
    /// Codex 가 5시간 창 사용률(<see cref="CodexPercent"/>)을 보는 것과 같은 기준이다.
    /// 리셋이 지난 창은 <see cref="AntigravityViewModel.ApplyQuota"/> 가 이미 걸러 낸다.
    /// </summary>
    internal static bool HasRecentAntigravityUsage(IReadOnlyList<QuotaGaugeRow> models) =>
        models.Any(m => m.Window is { } window && window <= TimeSpan.FromHours(5) && m.UsagePercent > 0);

    /// <summary>화면에서 켠 provider 만 휴대폰에 보낸다 — 사용자가 숨긴 provider 를 휴대폰에서 다시 보지 않게.</summary>
    /// <summary>
    /// 휴대폰 피드에 남길 provider — 화면에서 켠 공급자 + 키가 있으면 DeepSeek(100milionseek, #318).
    /// DeepSeek 은 표시 목록 체크박스가 없는 임시 섹션이라 키 유무로 정한다(키를 지우면 휴대폰에서도 바로 빠진다).
    /// </summary>
    internal static IReadOnlyCollection<string> MobileFeedProviders(NotificationSettings settings) =>
        string.IsNullOrEmpty(settings.HmsApiKeyProtected)
            ? settings.VisibleProviders
            : [.. settings.VisibleProviders, HmsUsageService.MobileProvider];

    /// <summary>Console 프로모션 크레딧(#354). 연결하지 않은 PC 에서는 서비스가 바로 NotConnected 를 돌려준다.</summary>
    private async Task RefreshConsoleCreditsAsync()
    {
        if (_consoleCredits == null) return;
        var result = await _consoleCredits.TryGetCreditsAsync();
        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => ApplyConsoleCreditsResult(result));
    }

    private void ApplyConsoleCreditsResult(ClaudeConsoleReadResult result)
    {
        ClaudeVm.ApplyConsoleCredits(result);
        RepublishClaudeMobileIfConsoleCreditsChanged();
    }

    /// <summary>
    /// 휴대폰 Claude 피드에 마지막으로 실은 재료(#367). Console 크레딧은 Claude 사용량과 따로(병렬로) 읽히므로, 크레딧만 바뀌었을 때
    /// 다음 Claude 갱신(최대 한 주기)을 기다리지 않고 같은 재료에 새 크레딧을 얹어 다시 보낸다.
    /// </summary>
    private sealed record ClaudeMobilePublish(
        string? AccountKey,
        string AccountLabel,
        UsageResponse? Usage,
        IReadOnlyList<AdditionalQuotaWindow> ModelLimits,
        UsageSyncLocalTotals? Today,
        string ErrorKind,
        DateTimeOffset QuotaObservedAtUtc,
        ClaudeConsoleCredits? ConsoleCredits);

    private ClaudeMobilePublish? _lastClaudeMobilePublish;

    private void PublishClaudeMobile(ClaudeMobilePublish publish) =>
        PublishMobile(UsageProviderKind.Claude, publish.AccountKey, publish.AccountLabel, () =>
        {
            var quota = CreateClaudeQuotaSnapshot(publish.Usage, publish.ModelLimits);
            // 다시 보낼 때도 할당량은 처음 읽은 시각 그대로 — 새로 찍으면 휴대폰이 낡은 값을 "방금 관측" 으로 고른다.
            if (quota is { HasData: true }) quota.ObservedAtUtc = publish.QuotaObservedAtUtc;
            return WithMobileCredits(quota, publish.ConsoleCredits, null);
        }, publish.Today, publish.ErrorKind);

    /// <summary>Console 크레딧이 마지막으로 휴대폰에 보낸 값과 다르면 Claude 피드를 바로 다시 보낸다(#367). UI 스레드에서 부른다.</summary>
    private void RepublishClaudeMobileIfConsoleCreditsChanged()
    {
        if (_lastClaudeMobilePublish is not { } last || !IsMobileProviderVisible(UsageProviderKind.Claude)) return;
        var current = ClaudeVm.CurrentConsoleCredits;
        if (Equals(last.ConsoleCredits, current)) return;
        var updated = last with { ConsoleCredits = current };
        _lastClaudeMobilePublish = updated;
        PublishClaudeMobile(updated);
    }

    /// <summary>이 PC 에서 Console 크레딧을 연결해 두었는가 — 설정 화면의 상태 문구용.</summary>
    public bool IsConsoleCreditsConnected => _consoleCredits?.HasSavedSession == true;

    /// <summary>마지막 Console 크레딧 조회가 실패한 이유(#356) — 형식 변화·응답 없음 등. 성공했으면 null.</summary>
    public string? ConsoleCreditsLastError => _consoleCredits?.LastError;

    /// <summary>
    /// 로그인 창을 열어 Console 을 연결한다. 실패하면 이유 문구를, 성공하면 null 을 돌려준다.
    /// </summary>
    public async Task<string?> ConnectConsoleCreditsAsync()
    {
        if (_consoleCredits == null) return Loc.ConsoleConnectCancelled;
        var result = await _consoleCredits.TryGetCreditsAsync(interactive: true);
        if (result.State != ClaudeConsoleSessionState.Ok)
            return _consoleCredits.LastError ?? Loc.ConsoleConnectCancelled;
        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => ApplyConsoleCreditsResult(result));
        return null;
    }

    /// <summary>이번 달 API 키별 비용(#382) — 크레딧 줄을 눌러 여는 창이 부른다.</summary>
    public Task<ConsoleKeyCostResult> GetConsoleKeyCostsAsync() =>
        _consoleCredits?.TryGetMonthlyKeyCostsAsync() ?? Task.FromResult(ConsoleKeyCostResult.NotConnected);

    public async Task DisconnectConsoleCreditsAsync()
    {
        if (_consoleCredits == null) return;
        await _consoleCredits.DisconnectAsync();
        await System.Windows.Application.Current.Dispatcher.InvokeAsync(
            () => ApplyConsoleCreditsResult(ClaudeConsoleReadResult.NotConnected));
    }

    /// <summary>DeepSeek(100milionseek) 일일 한도를 읽고 휴대폰 피드에 싣는다(#318).</summary>
    private async Task RefreshHmsAsync()
    {
        await HmsVm.RefreshAsync();
        PublishHmsMobile(HmsVm.LastResult, DateTimeOffset.Now);
    }

    /// <summary>
    /// 계정 키는 API 키의 지문 — 여러 PC 가 같은 키를 쓰면 휴대폰에서 카드 하나로 묶이고, 키 원문은 나가지 않는다.
    /// 싣기 직전에 지금 저장된 키를 다시 본다(#319 리뷰): 조회 중에 키를 지우거나 바꾸면 늦게 끝난 옛 키의 결과가
    /// 설정 저장 때 뺀 카드를 되살렸다(그 뒤 키 없는 조회는 아무것도 안 하므로 최대 6시간 남았다).
    /// </summary>
    private void PublishHmsMobile(HmsReadResult? result, DateTimeOffset now)
    {
        switch (DecideHmsMobile(result, CurrentHmsKeyId()))
        {
            case HmsMobileAction.Remove:
                Mobile.Feed.Remove(HmsUsageService.MobileProvider);
                break;
            case HmsMobileAction.Publish:
                PublishMobile(HmsUsageService.MobileProvider, result!.KeyId, "",
                    () => HmsViewModel.CreateMobileQuota(result, now), null, HmsMobileErrorKind(result.State));
                break;
        }
    }

    /// <summary>
    /// 휴대폰 피드 <c>errorKind</c>(#320). 키 거절은 <see cref="MobileProtocol.AuthFailedErrorKind"/> 로 따로 보내 휴대폰 카드가
    /// "PC 에서 키를 다시 넣어 주세요" 를 보인다 — 일시 실패(<c>source_error</c>)와 섞이면 값이 멈춘 이유를 알 수 없다.
    /// </summary>
    internal static string HmsMobileErrorKind(HmsReadState state) => state switch
    {
        HmsReadState.Ok => "",
        HmsReadState.InvalidKey => MobileProtocol.AuthFailedErrorKind,
        _ => "source_error",
    };

    internal enum HmsMobileAction { Skip, Publish, Remove }

    /// <summary>
    /// 키가 없으면(지금 설정 기준) 피드에서 뺀다. 결과가 지금 키의 것이 아니면(조회 중에 키가 바뀜) 건너뛴다 —
    /// 다음 조회가 새 키로 싣는다.
    /// </summary>
    internal static HmsMobileAction DecideHmsMobile(HmsReadResult? result, string? currentKeyId)
    {
        if (currentKeyId is null || result?.State == HmsReadState.NoKey) return HmsMobileAction.Remove;
        if (result is null || !string.Equals(result.KeyId, currentKeyId, StringComparison.Ordinal)) return HmsMobileAction.Skip;
        return HmsMobileAction.Publish;
    }

    /// <summary>지금 저장된 DeepSeek 키의 지문. 키가 없거나 풀 수 없으면 null.</summary>
    private string? CurrentHmsKeyId() =>
        MobileSecret.Unprotect(HmsApiKeyProtected)?.Trim() is { Length: > 0 } key ? HmsUsageService.KeyFingerprint(key) : null;

    private bool IsMobileProviderVisible(string provider) => provider switch
    {
        UsageProviderKind.Claude => IsClaudeEnabled,
        UsageProviderKind.Codex => IsCodexEnabled,
        UsageProviderKind.OpenCode => IsOpenCodeEnabled,
        UsageProviderKind.Antigravity => IsAntigravityEnabled,
        _ => false,
    };

    /// <summary>
    /// 휴대폰 앱 푸시가 알림을 계정으로 구분하게 붙이는 계정(#262). 휴대폰 사용량 피드와 같은 키·표시 이름이라
    /// 알림의 계정 해시가 계정 카드의 해시와 같다. 그 계정의 별명(#307)도 싣는다 — 제목 앞 "[별명]".
    /// </summary>
    internal PushAccount ClaudePushAccount()
    {
        var key = CurrentClaudeMobileAccountKey();
        return new(UsageProviderKind.Claude, key, _claudeAccount.GetLabel(), AccountAlias.Find(_claudeAccountAliases, key));
    }

    /// <summary>지금 로그인한 Claude 계정의 휴대폰용 계정 키. 별명(#307)도 이 키로 붙는다. 로그아웃이면 null.</summary>
    private string? CurrentClaudeMobileAccountKey() =>
        BuildClaudeMobileAccountKey(CurrentClaudeOrgUuid(), _claudeAccount.GetAccountUuid());

    /// <summary>
    /// PC 간 동기화에 실을 이 계정의 별명 기록(#313). 별명 키를 모르거나(로그아웃) 이 PC 에 기록이 없으면 null —
    /// 한 번도 넣지 않은 PC 가 "없음" 을 보내 다른 PC 의 별명을 지우지 않게 한다. 지운 기록은 Alias "" 로 나간다.
    /// </summary>
    private UsageSyncAccountAlias? ClaudeSyncAlias(string? mobileAccountKey) =>
        AccountAlias.Entry(_claudeAccountAliases, mobileAccountKey) is { } entry
            ? new UsageSyncAccountAlias
            {
                KeyHash = ClaudeAliasKeyHash(mobileAccountKey!),
                Alias = entry.Alias,
                UpdatedAtUtc = entry.UpdatedAtUtc,
            }
            : null;

    /// <summary>
    /// 별명 키의 해시. 동기화 스냅샷의 계정 해시는 조직 단위라, 팀 조직에서 다른 사람의 별명을 따르지 않게 이것으로 다시 가른다.
    /// </summary>
    internal static string ClaudeAliasKeyHash(string mobileAccountKey) =>
        UsageSyncService.BuildAccountHash(UsageProviderKind.Claude, mobileAccountKey);

    /// <summary>
    /// Input : 지금 계정의 별명 키, 동기화로 모은 스냅샷(이 PC 것 포함)
    /// Output: 없음(다른 PC 의 더 최근 별명이면 이 PC 에도 적용·저장)
    /// 핵심 로직: 같은 계정을 보는 다른 PC 가 더 최근에 바꾼 별명(지운 것 포함)을 따른다(#313). 갱신은 백그라운드에서 돌므로
    ///           적용은 UI 스레드에서, 그 사이 이 PC 에서 바꿨거나 계정이 바뀌었을 수 있어 그곳에서 다시 판단한다.
    ///           휴대폰 계정 카드는 다음 갱신 때 새 이름으로 간다.
    /// </summary>
    internal void AdoptSyncedClaudeAlias(string? mobileAccountKey, IEnumerable<UsageSyncSnapshot> snapshots)
    {
        if (mobileAccountKey is null) return;
        var incoming = AccountAlias.PickSynced(snapshots, ClaudeAliasKeyHash(mobileAccountKey), _usageSync.DeviceId);
        if (incoming is null || !AccountAlias.Wins(incoming, AccountAlias.Entry(_claudeAccountAliases, mobileAccountKey))) return;

        void Apply()
        {
            if (!AccountAlias.Wins(incoming, AccountAlias.Entry(_claudeAccountAliases, mobileAccountKey))) return;
            _claudeAccountAliases = AccountAlias.Adopt(_claudeAccountAliases, mobileAccountKey, incoming);
            if (CurrentClaudeMobileAccountKey() == mobileAccountKey)
                ClaudeAccountAlias = AccountAlias.Find(_claudeAccountAliases, mobileAccountKey);
            SaveSettings();
        }

        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher) _ = dispatcher.InvokeAsync(Apply);
        else Apply();
    }

    /// <summary>휴대폰 계정 카드에 보낼 Claude 계정 이름 — 그 계정의 별명(#307)이 있으면 별명, 없으면 프로필 이름.</summary>
    internal string ClaudeMobileAccountLabel(string? mobileAccountKey) =>
        AccountAlias.Display(AccountAlias.Find(_claudeAccountAliases, mobileAccountKey), _claudeAccount.GetLabel());

    /// <summary>Codex 표시 이름은 id_token 의 <c>name</c>(이메일은 보내지 않는다, #266) — 피드와 같은 값.</summary>
    private static PushAccount CodexPushAccount() =>
        new(UsageProviderKind.Codex, CodexUsageMonitor.GetCurrentAccountIdentity(), CodexUsageMonitor.GetCurrentAccountName());

    /// <summary>
    /// 지금 이 PC 에 로그인한 Claude 조직(orgUuid). 히스토리 구분·계정 전환 감지·PC 간 동기화·알림 키·휴대폰 계정 카드가
    /// 모두 이 값으로 계정을 가른다(#275) — Claude 계정이 필요하면 <c>_credentials.GetOrganizationUuid()</c> 를 직접
    /// 부르지 말고 이것을 쓴다.
    /// </summary>
    private string? CurrentClaudeOrgUuid() =>
        ResolveClaudeOrgUuid(_credentials.GetOrganizationUuid(), _credentials.HasCredentials(), _claudeAccount.GetOrganizationUuid());

    /// <summary>
    /// Input : 자격 파일(<c>~/.claude/.credentials.json</c>)의 organizationUuid, 자격 파일이 있는지, 프로필(<c>~/.claude.json</c>
    ///         <c>oauthAccount</c>)의 organizationUuid
    /// Output: 계정을 가르는 orgUuid. 모르면 null
    /// 핵심 로직: 최근 Claude Code 는 자격 파일에 organizationUuid 를 쓰지 않고 프로필에만 둔다(#275). 그대로 두면 계정 키가
    ///           늘 비어 휴대폰은 같은 계정 PC 들을 합치지 못하고, PC 간 동기화는 다른 계정 PC 까지 한 계정으로 묶는다.
    ///           자격 파일에 값이 있으면 예전처럼 그것을 쓰고(이미 쌓인 히스토리 구분이 바뀌지 않게), 없을 때만 프로필 값을 쓴다.
    ///           자격 파일이 없으면(로그아웃) 프로필에 예전 계정이 남아 있어도 null — 로그인하지 않은 PC 가 계정을 가진 척하지 않게.
    /// </summary>
    internal static string? ResolveClaudeOrgUuid(string? credentialsOrgUuid, bool hasCredentials, string? profileOrgUuid)
    {
        if (!string.IsNullOrWhiteSpace(credentialsOrgUuid)) return credentialsOrgUuid;
        return hasCredentials && !string.IsNullOrWhiteSpace(profileOrgUuid) ? profileOrgUuid.Trim() : null;
    }

    /// <summary>
    /// Claude 의 휴대폰용 계정 키. 기존 동기화·기록은 orgUuid 를 계정으로 쓰지만, Team·Enterprise 조직은 여러 사람이
    /// 같은 orgUuid 를 쓰고 할당량은 사람마다 따로다. 휴대폰은 "같은 계정이면 한 카드" 로 합치므로 다른 사람을
    /// 합치지 않게 accountUuid 를 덧붙인다(읽지 못하면 orgUuid 만 — 기존 동기화와 같은 기준).
    /// </summary>
    internal static string? BuildClaudeMobileAccountKey(string? orgUuid, string? accountUuid)
    {
        if (string.IsNullOrWhiteSpace(orgUuid)) return null;
        return string.IsNullOrWhiteSpace(accountUuid) ? orgUuid.Trim() : $"{orgUuid.Trim()}|{accountUuid.Trim()}";
    }

    /// <summary>
    /// Input : provider, 계정 키, 표시 이름, 할당량 생성기, 오늘 합계, 오류 종류
    /// Output: 없음(휴대폰 피드 갱신)
    /// 핵심 로직: 동기화 폴더와 무관하게 늘 넣는다(휴대폰만 쓰는 사용자도 있다). 할당량은 동기화용과 따로 만든다 —
    ///           동기화 쪽이 같은 객체의 관측 시각을 채워 넣으므로 공유하면 두 경로가 서로 영향을 준다.
    ///           실패해도 사용량 갱신 흐름을 끊지 않는다.
    /// </summary>
    private void PublishMobile(
        string provider,
        string? accountKey,
        string accountLabel,
        Func<UsageSyncQuotaSnapshot?> quota,
        UsageSyncLocalTotals? today,
        string? errorKind)
    {
        try
        {
            Mobile.Publish(provider, accountKey, accountLabel, quota(), today, errorKind ?? "");
        }
        catch (Exception ex)
        {
#if DEBUG
            Debug.WriteLine($"[MainViewModel] mobile publish failed for {provider}: {ex}");
#endif
            GC.KeepAlive(ex);
        }
    }

    private bool IsUsageSyncReady =>
        UsageSyncEnabled && !string.IsNullOrWhiteSpace(UsageSyncFolderPath);

    /// <summary>공유 폴더 동기화든 PC 직접 동기화(#223)든 하나라도 켜져 있는가.</summary>
    private bool IsAnySyncActive => IsUsageSyncReady || Mobile.IsPeerSyncActive;

    /// <summary>공유 폴더가 없으면 빈 문자열 — SelectQuotaCandidates 가 어제 폴더를 읽지 않게.</summary>
    private string SyncFolderOrEmpty => IsUsageSyncReady ? UsageSyncFolderPath : "";

    /// <summary>
    /// Input : 이 PC 가 방금 만든 스냅샷, provider·계정 키·오늘 날짜, 계정을 모를 때 그룹의 계정으로 대신할지
    /// Output: (오늘 스냅샷들 — 토큰 합산용, 할당량 후보 풀 — 어제 것까지)
    /// 핵심 로직: 두 동기화 경로를 한 목록으로 합친다. 공유 폴더 → 쓰고 읽는다(기존과 같음). PC 직접 동기화 → 이 PC 값을 그룹에
    ///           내보내고(PublishLocal) 다른 PC 값을 받는다. 같은 PC 가 두 경로로 다 들어오면 더 새로운 것 하나만 남긴다 —
    ///           그렇지 않으면 그 PC 의 토큰이 두 번 더해진다.
    ///           계정 키가 없는 PC(Claude Code 미설치·로그아웃)는 그룹에서 가장 최근에 관측된 계정을 대신 보여 준다(#223) —
    ///           공유 폴더는 계정 해시로 폴더가 나뉘어 이 경우 아무것도 못 읽었다.
    /// </summary>
    private (IReadOnlyList<UsageSyncSnapshot> Today, IReadOnlyList<UsageSyncSnapshot> QuotaPool) GatherSyncSnapshots(
        UsageSyncSnapshot local, string provider, string? accountKey, DateOnly today, bool fallbackToAnyAccount)
    {
        var collected = new List<UsageSyncSnapshot>();
        if (IsUsageSyncReady)
        {
            _usageSync.WriteSnapshot(UsageSyncFolderPath, local);
            var read = _usageSync.ReadSnapshots(UsageSyncFolderPath, provider, accountKey, today);
            collected.AddRange(read.Snapshots);
            // 읽지 못한 파일(깨진 JSON·다른 계약)은 건너뛰되 진단 로그에 파일마다 한 번 남긴다(#113).
            foreach (var diagnostic in read.Diagnostics)
                DiagnosticLog.Once($"sync-read:{diagnostic.Path}:{diagnostic.Reason}",
                    $"usage sync: skipped {diagnostic.Path} ({diagnostic.Reason})");
        }
        else
        {
            collected.Add(local);
        }

        var peers = Mobile.PeerSync;
        peers.PublishLocal(local);
        var hash = local.AccountHash;
        if (fallbackToAnyAccount && string.IsNullOrWhiteSpace(accountKey) && peers.MostRecentAccountHash(provider) is { } groupHash)
            hash = groupHash;
        collected.AddRange(peers.Read(provider, hash, today));

        var todaySnapshots = collected
            .GroupBy(s => s.DeviceId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(s => s.ObservedAtUtc).First())
            .ToList();
        // 할당량 후보에는 어제·내일 날짜의 값도 넣는다 — 시간대가 다른 PC 는 다른 날짜로 쓴다(#158). 할당량은 계정 단위라
        // 그 PC 의 날짜와 상관없이 지금 값이다. 토큰 합산(todaySnapshots)은 그 날짜의 값만 더한다.
        IReadOnlyList<UsageSyncSnapshot> pool =
            [.. todaySnapshots, .. peers.Read(provider, hash, today.AddDays(-1)), .. peers.Read(provider, hash, today.AddDays(1))];
        return (todaySnapshots, pool);
    }

    /// <summary>
    /// 할당량 후보 풀(오늘 + PC 동기화의 어제·내일)에 공유 폴더의 어제·내일 날짜 스냅샷을 더한다. 할당량 선택
    /// (<see cref="UsageSyncService.SelectQuotaCandidates"/>)은 폴더의 옆 날짜를 스스로 읽지만, 크레딧·추가 한도 선택은 이 목록만 본다.
    /// </summary>
    private IEnumerable<UsageSyncSnapshot> AdjacentDatePool(string provider, DateOnly today, IReadOnlyList<UsageSyncSnapshot> quotaPool) =>
        WithAdjacentFolderDates(_usageSync, SyncFolderOrEmpty, provider, today, quotaPool);

    /// <summary>폴더가 없으면(빈 문자열) 풀 그대로 — <see cref="UsageSyncService.ReadSnapshots"/> 가 빈 경로면 아무것도 읽지 않는다.</summary>
    internal static IEnumerable<UsageSyncSnapshot> WithAdjacentFolderDates(
        UsageSyncService sync, string syncFolder, string provider, DateOnly today, IReadOnlyList<UsageSyncSnapshot> pool) =>
        pool
            .Concat(sync.ReadSnapshots(syncFolder, provider, null, today.AddDays(-1)).Snapshots)
            .Concat(sync.ReadSnapshots(syncFolder, provider, null, today.AddDays(1)).Snapshots);

    private TimeSpan UsageSyncApiTtl =>
        TimeSpan.FromMinutes(Math.Clamp(UsageSyncApiSnapshotTtlMinutes, 1, 60));

    private TimeSpan UsageSyncLocalTtl =>
        TimeSpan.FromHours(Math.Clamp(UsageSyncLocalSnapshotTtlHours, 1, 168));

    private TimeSpan UsageSyncQuotaTtl(string provider) =>
        UsageSyncQuotaTtl(provider, UsageSyncApiSnapshotTtlMinutes);

    internal static TimeSpan UsageSyncQuotaTtl(string provider, int configuredMinutes) =>
        provider == UsageProviderKind.OpenCode
            ? TimeSpan.FromMinutes(Math.Max(
                Math.Clamp(configuredMinutes, 1, 60),
                OpenCodeWebUsageService.CachedFallbackMaxAge.TotalMinutes))
            : TimeSpan.FromMinutes(Math.Clamp(configuredMinutes, 1, 60));

    private UsageSyncQuotaCandidates TrySyncClaudeUsage(
        string? accountKey,
        UsageResponse? usage,
        IReadOnlyList<AdditionalQuotaWindow> modelLimits,
        SessionStats sessionStats,
        string errorKind,
        out UsageSyncMergedLocalTotals? mergedTotals)
    {
        mergedTotals = null;
        var mobileKey = BuildClaudeMobileAccountKey(accountKey, _claudeAccount.GetAccountUuid());
        if (IsMobileProviderVisible(UsageProviderKind.Claude))
        {
            var publish = new ClaudeMobilePublish(mobileKey, ClaudeMobileAccountLabel(mobileKey), usage, modelLimits,
                CreateLocalTotals(sessionStats), errorKind, DateTimeOffset.UtcNow, ClaudeVm.CurrentConsoleCredits);
            _lastClaudeMobilePublish = publish;
            PublishClaudeMobile(publish);
        }
        if (!IsAnySyncActive)
            return UsageSyncQuotaCandidates.None;

        try
        {
            var snapshot = _usageSync.CreateSnapshot(
                UsageProviderKind.Claude,
                accountKey,
                CreateClaudeQuotaSnapshot(usage, modelLimits),
                CreateLocalTotals(sessionStats),
                errorKind);
            // 이 계정의 별명 기록(#313)을 같이 보낸다 — 같은 계정을 보는 다른 PC 가 따른다.
            snapshot.AccountAlias = ClaudeSyncAlias(mobileKey);
            var today = DateOnly.FromDateTime(DateTime.Now);
            // Claude Code 에 로그인하지 않은 PC(계정 키 없음)도 그룹의 다른 PC 가 본 계정을 보여 준다(#223).
            var (todaySnapshots, quotaPool) = GatherSyncSnapshots(snapshot, UsageProviderKind.Claude, accountKey, today,
                fallbackToAnyAccount: true);
            MarkUsageSyncSucceeded(UsageProviderKind.Claude);
            AdoptSyncedClaudeAlias(mobileKey, quotaPool);
            mergedTotals = _usageSync.MergeLocalTotals(todaySnapshots, UsageSyncLocalTtl);
            // 신선한 값과 최후 폴백(로컬 API 가 실패/쿨다운 중일 때만 쓴다)을 함께 고른다.
            // 선택 규칙은 모든 provider 가 UsageSyncService.SelectQuotaCandidates 하나를 공유한다.
            return _usageSync.SelectQuotaCandidates(
                SyncFolderOrEmpty, UsageProviderKind.Claude, accountKey, today, quotaPool, UsageSyncApiTtl);
        }
        catch (Exception ex)
        {
            MarkUsageSyncFailed(UsageProviderKind.Claude, ex);
            return UsageSyncQuotaCandidates.None;
        }
    }

    /// <summary>
    /// provider 한 개의 스냅샷을 공유 폴더에 쓰고, 다른 PC 것까지 읽어 합산 토큰과 최신 할당량을 돌려준다.
    /// Claude 와 달리 계정 키를 두지 않는다 — 이 provider 들은 로컬 로그만 보고 계정을 특정할 수 없다.
    /// </summary>
    private UsageSyncProviderResult TrySyncProviderSnapshot(
        string provider,
        ProviderUsageSnapshot snapshot)
    {
        if (IsMobileProviderVisible(provider))
            PublishMobile(provider,
                provider == UsageProviderKind.Codex ? CodexUsageMonitor.GetCurrentAccountIdentity() : null,
                provider == UsageProviderKind.Codex ? CodexUsageMonitor.GetCurrentAccountName() ?? "" : "",
                () => provider == UsageProviderKind.Codex
                    ? WithMobileCredits(CreateProviderQuotaSnapshot(provider, snapshot), null, snapshot.Credits)
                    : CreateProviderQuotaSnapshot(provider, snapshot),
                CreateLocalTotals(snapshot),
                ClassifyProviderError(snapshot.ErrorMessage));
        if (!IsAnySyncActive)
            return UsageSyncProviderResult.Empty;

        try
        {
            // 폴더는 계정 없이 묶고(로그인 없는 PC 도 읽게), 다른 계정에 로그인한 PC 의 할당량은 계정 식별자 해시로 거른다(#113).
            var accountIdHash = provider == UsageProviderKind.Codex
                ? UsageSyncService.BuildAccountIdHash(provider, CodexUsageMonitor.GetCurrentAccountIdentity())
                : null;
            var localSnapshot = _usageSync.CreateSnapshot(
                provider,
                null,
                CreateProviderSyncQuotaSnapshot(provider, snapshot),
                CreateLocalTotals(snapshot),
                ClassifyProviderError(snapshot.ErrorMessage));
            localSnapshot.AccountIdHash = accountIdHash;
            var today = DateOnly.FromDateTime(DateTime.Now);
            var (todaySnapshots, quotaPool) = GatherSyncSnapshots(localSnapshot, provider, null, today, fallbackToAnyAccount: false);
            MarkUsageSyncSucceeded(provider);
            return new UsageSyncProviderResult(
                _usageSync.MergeLocalTotals(todaySnapshots, UsageSyncLocalTtl),
                // 할당량은 합산하지 않는다 — 계정 단위 값이라 가장 최근에 관측한 PC 것을 쓴다.
                // OpenCode 는 공식 웹 할당량만 공유한다.
                UsageSyncSharesAccountQuota(provider)
                    ? _usageSync.SelectQuotaCandidates(
                        SyncFolderOrEmpty, provider, null, today, quotaPool, UsageSyncQuotaTtl(provider), accountIdHash)
                    : UsageSyncQuotaCandidates.None,
                // 크레딧·추가 한도도 계정 단위라 할당량처럼 어제·내일 날짜 값까지 본다 — 시간대가 다른 PC 가 보낸 값(#158, PR #368 리뷰).
                [.. AdjacentDatePool(provider, today, quotaPool).Where(s => UsageSyncService.IsSameAccountOrUnknown(s, accountIdHash))]);
        }
        catch (Exception ex)
        {
            MarkUsageSyncFailed(provider, ex);
            return UsageSyncProviderResult.Empty;
        }
    }

    /// <summary>
    /// 이 provider 의 할당량이 "계정 단위"라서 기기 간에 공유해도 되는가.
    /// Codex·Antigravity·OpenCode 공식 웹 할당량은 서버가 계정별로 내려주므로 어느 PC 에서 봐도 같은 값이다.
    /// 기기마다 따로 계산하는 값(로컬 토큰을 그 PC 의 최근 최대치로 나눈 비율 등)은 다른 PC 것을 가져다 쓰면
    /// 남의 기기 기준을 내 화면에 표시하는 셈이 되므로 여기에 넣지 않는다.
    /// </summary>
    internal static bool UsageSyncSharesAccountQuota(string provider) =>
        provider is UsageProviderKind.Codex or UsageProviderKind.Antigravity or UsageProviderKind.OpenCode;

    /// <summary>
    /// 동기화 1회 결과 — 기기 합산 토큰과, 계정 단위 provider 라면 할당량 후보
    /// (<see cref="UsageSyncQuotaCandidates"/>: 신선한 값 · 최후 폴백 · 안내용 최신 관측),
    /// 그리고 오늘 폴더에서 읽은 스냅샷 전부(이 PC 것 포함 — 후보 하나로 고를 수 없는 값을 따로 고를 때 쓴다).
    /// </summary>
    private readonly record struct UsageSyncProviderResult(
        UsageSyncMergedLocalTotals? MergedTotals,
        UsageSyncQuotaCandidates Quota,
        IReadOnlyList<UsageSyncSnapshot> Snapshots)
    {
        public static UsageSyncProviderResult Empty => new(null, UsageSyncQuotaCandidates.None, []);
    }

    /// <summary>
    /// 이 PC 가 받은 Claude 할당량을 동기화 스냅샷으로. 모델 한정 한도(#187)는 Codex 추가 한도와 같은
    /// <c>AdditionalQuotas</c> 필드에 싣는다 — 모양(한도 ID·이름·사용률·리셋·창·관측 시각)이 같고, 필드 추가라
    /// 스키마 버전을 올리지 않는다(구버전 PC 는 이 필드를 무시한다).
    /// </summary>
    internal static UsageSyncQuotaSnapshot? CreateClaudeQuotaSnapshot(
        UsageResponse? usage, IReadOnlyList<AdditionalQuotaWindow> modelLimits)
    {
        if (usage?.FiveHour is null && usage?.SevenDay is null)
            return null;

        var extra = usage.ExtraUsage;
        var extraHasLimit = extra?.MonthlyLimit.HasValue == true;
        var extraUsagePercent = extraHasLimit
            ? ClaudeExtraUsageText.Percent(extra)
            : (double?)null;
        // 꺼져 있어도 켠 적 있는 계정이면 "금액 · 꺼진 이유" 를 싣는다(#353) — 받는 PC·휴대폰도 이 PC 와 같은 줄을 보인다.
        // 추가 사용을 써 본 적 없는 계정이면 Describe 가 "" 라 받는 쪽은 줄을 숨긴다(예전과 같음).
        var extraCreditsLabel = ClaudeExtraUsageText.Describe(extra);

        return new UsageSyncQuotaSnapshot
        {
            HasData = usage.FiveHour is not null || usage.SevenDay is not null,
            ShortUsagePercent = usage.FiveHour?.UsagePercent ?? 0,
            ShortResetAt = usage.FiveHour?.ResetsAtParsed,
            LongUsagePercent = usage.SevenDay?.UsagePercent ?? 0,
            LongResetAt = usage.SevenDay?.ResetsAtParsed,
            ExtraUsageEnabled = extra?.IsEnabled == true,
            ExtraHasLimit = extra?.IsEnabled == true && extraHasLimit,
            ExtraUsagePercent = extraUsagePercent,
            ExtraCreditsLabel = extraCreditsLabel,
            ExtraUsage = ClaudeExtraUsageText.IsVisible(extra) ? UsageSyncExtraUsage.From(extra) : null,
            AdditionalQuotas = ToSyncAdditionalQuotas(modelLimits),
        };
    }

    /// <summary>
    /// 휴대폰 피드용 할당량에 크레딧을 더한다(#365). 동기화 스냅샷에는 부르지 않는다 — Console 크레딧은 그 PC 의 웹 세션으로,
    /// Codex 크레딧은 Direct API 로만 읽는 값이라 다른 PC 가 이어 받을 규칙이 없다.
    /// 할당량이 없으면(조회 실패) 그대로 null — 피드가 같은 계정의 직전 쿼터(크레딧 포함)를 잇는다.
    /// PC 의 크레딧 줄 숨김 설정은 PC 화면 옵션이라 여기서 보지 않는다(추가 사용 문구와 같음).
    /// </summary>
    internal static UsageSyncQuotaSnapshot? WithMobileCredits(
        UsageSyncQuotaSnapshot? quota, ClaudeConsoleCredits? console, CodexCredits? codex)
    {
        if (console is null && codex is null) return quota;
        // 할당량이 없어도(Codex 리셋 시각 없음·조회 실패) 크레딧은 보낸다(#367) — HasData=false 라 게이지는 없고, 피드는 직전 할당량이
        // 있으면 그것을 잇는다(그 할당량에도 크레딧이 실려 있다). 직전 할당량이 없을 때만 크레딧 줄이 이 값으로 보인다.
        quota ??= new UsageSyncQuotaSnapshot { HasData = false };
        quota.ConsoleCredits = UsageSyncConsoleCredits.From(console);
        quota.CodexCredits = UsageSyncCodexCredits.From(codex);
        // 크레딧을 실제로 읽은 시각 — 캐시·일시 실패로 이어 보이는 옛 값에 갱신 시각을 찍지 않는다(PR #371 리뷰).
        quota.CreditsObservedAtUtc = console?.ReadAtUtc ?? codex?.ReadAtUtc;
        return quota;
    }

    /// <summary>
    /// 공유 폴더·PC 직접 동기화에 싣는 provider 할당량. Codex 는 이 PC 가 Direct API 로 읽은 크레딧 잔액도 싣는다(#353) —
    /// 크레딧은 계정 단위라, Direct API 로 읽지 못한 PC(로그 폴백·로그인 없음)가 다른 PC 값을 보여 줄 수 있다.
    /// 할당량(리셋 시각)이 없어도 크레딧만 담은 쿼터(HasData=false)로 보낸다.
    /// </summary>
    internal static UsageSyncQuotaSnapshot? CreateProviderSyncQuotaSnapshot(string provider, ProviderUsageSnapshot snapshot)
    {
        var quota = CreateProviderQuotaSnapshot(provider, snapshot);
        if (provider != UsageProviderKind.Codex || snapshot.Credits is not { } credits) return quota;
        quota ??= new UsageSyncQuotaSnapshot { HasData = false };
        quota.CodexCredits = UsageSyncCodexCredits.From(credits);
        quota.CreditsObservedAtUtc = credits.ReadAtUtc;
        return quota;
    }

    /// <summary>
    /// 보여 줄 Codex 크레딧(#353). 이 PC 가 Direct API 로 읽었으면 없어도(null) 그것이 정답이다 — 지금 계정에 크레딧이 없다는 뜻.
    /// 그렇지 않으면 같은 계정 PC 들의 동기화 값 중 크레딧을 가장 최근에 읽은 것(하루 안). 크레딧 시각이 없는(옛 버전) 스냅샷은
    /// 할당량 시각, 그것도 없으면 스냅샷 시각으로 본다.
    /// </summary>
    internal static CodexCredits? SelectCodexCredits(
        ProviderUsageSnapshot local, IEnumerable<UsageSyncSnapshot> syncedSnapshots, DateTimeOffset now)
    {
        if (local.DataSource == CodexUsageMonitor.DirectApiSource || local.Credits is not null)
            return local.Credits;

        return syncedSnapshots
            .Where(s => s.Quota?.CodexCredits is not null)
            .Select(s => (Credits: s.Quota!.CodexCredits!, ObservedAt: s.Quota.CreditsObservedAtUtc ?? s.Quota.ObservedAtUtc ?? s.ObservedAtUtc))
            .Where(c => c.ObservedAt <= now.AddMinutes(5) && now - c.ObservedAt <= UsageSyncService.LastResortMaxAge)
            .OrderByDescending(c => c.ObservedAt)
            .Select(c => new CodexCredits(c.Credits.Balance, c.Credits.Unlimited))
            .FirstOrDefault();
    }

    private static UsageSyncAdditionalQuota[] ToSyncAdditionalQuotas(IEnumerable<AdditionalQuotaWindow> windows) =>
        [.. windows.Select(window => new UsageSyncAdditionalQuota
        {
            LimitId = window.LimitId,
            LimitName = window.LimitName,
            UsagePercent = window.UsagePercent,
            ResetAt = window.ResetAt,
            WindowMinutes = window.WindowMinutes,
            ObservedAt = window.ObservedAt,
        })];

    internal static UsageSyncQuotaSnapshot? CreateProviderQuotaSnapshot(string provider, ProviderUsageSnapshot snapshot)
    {
        if (provider == UsageProviderKind.OpenCode)
        {
            var usage = snapshot.OpenCodeDetails?.WebUsage;
            if (usage is null)
                return null;

            return new UsageSyncQuotaSnapshot
            {
                HasData = true,
                ObservedAtUtc = usage.ObservedAtUtc,
                OpenCode = new UsageSyncOpenCodeQuota
                {
                    Rolling = CreateOpenCodeQuotaWindow(usage.Rolling, OpenCodeViewModel.RollingWindowLength),
                    Weekly = CreateOpenCodeQuotaWindow(usage.Weekly, OpenCodeViewModel.WeeklyWindowLength),
                    Monthly = CreateOpenCodeQuotaWindow(usage.Monthly, OpenCodeViewModel.MonthlyWindowLength(usage.Monthly.ResetAt)),
                    Product = usage.Product,
                    ExtraUsageEnabled = usage.ExtraUsageEnabled,
                    CreditsUsd = usage.CreditsUsd,
                    Subscription = usage.Subscription.ToString(),
                    PeriodEndsAt = usage.PeriodEndsAt,
                },
            };
        }

        // 기기 단위로 계산되는 percent 는 공유하지 않는다 — 남의 PC 기준이 내 화면에 뜨는 것을 막는다.
        if (!UsageSyncSharesAccountQuota(provider))
            return null;

        // 리셋 시각이 있어야 창을 특정할 수 있다. 사용률만 있고 창을 모르면 시간선을 그릴 수 없고,
        // 받는 쪽에서 "지금 창의 값"인지도 확인할 수 없으므로 공유하지 않는다.
        if (snapshot.ShortResetAt is null && snapshot.LongResetAt is null)
            return null;

        return new UsageSyncQuotaSnapshot
        {
            HasData = true,
            ShortUsagePercent = snapshot.ShortUsagePercent,
            ShortResetAt = snapshot.ShortResetAt,
            IsShortResetEstimated = snapshot.IsShortResetEstimated,
            ShortWindowMinutes = snapshot.ShortWindowMinutes,
            LongUsagePercent = snapshot.LongUsagePercent,
            LongResetAt = snapshot.LongResetAt,
            LongWindowMinutes = snapshot.LongWindowMinutes,
            HasLongWindow = snapshot.LongWindowMinutes is not null || snapshot.LongResetAt is not null,
            PlanType = snapshot.PlanType ?? "",
            AdditionalQuotas = ToSyncAdditionalQuotas(snapshot.AdditionalQuotas),
        };
    }

    /// <summary>
    /// Codex 추가 한도(#182)를 어디서 가져올지 정한다.
    /// 추가 한도는 Direct API 만 빠짐없이 주므로, 이 PC 가 API 로 읽었으면 비어 있어도 그 값이 정답이다
    /// (지금 걸린 추가 한도가 없다는 뜻 — 다른 PC 의 옛 값으로 채우면 이미 없어진 한도가 되살아난다).
    /// 그렇지 않으면(로그 폴백·조회 실패) 이 PC 로그 값과 동기화 폴더 스냅샷의 값을 모아, 한도마다 가장 최근에
    /// 관측된 출처를 쓴다 — 계정 단위 값이라 옮겨도 맞고, 며칠 전 로그 값이 다른 PC 가 방금 본 값을 가리지 않는다.
    /// 기본 창용 할당량 후보(<see cref="UsageSyncQuotaCandidates"/>)를 쓰지 않는 이유: 가장 최근 스냅샷 하나만 고르므로
    /// 방금 쓴 이 PC 스냅샷(추가 한도 없음)이 거의 항상 뽑혀 다른 PC 의 값이 버려진다.
    /// </summary>
    internal static IReadOnlyList<AdditionalQuotaWindow> SelectCodexAdditionalQuotas(
        ProviderUsageSnapshot local, IEnumerable<UsageSyncSnapshot> syncedSnapshots, DateTimeOffset now)
    {
        if (local.DataSource == CodexUsageMonitor.DirectApiSource)
            return local.AdditionalQuotas;

        var candidates = local.AdditionalQuotas
            .Concat(syncedSnapshots.SelectMany(ToAdditionalQuotaWindows))
            .Where(window => window.ResetAt is { } reset && reset > now);

        return [.. candidates
            .GroupBy(window => window.LimitId, StringComparer.OrdinalIgnoreCase)
            .SelectMany(limit =>
            {
                var newest = limit.Max(window => window.ObservedAt ?? DateTimeOffset.MinValue);
                return limit
                    .Where(window => (window.ObservedAt ?? DateTimeOffset.MinValue) == newest)
                    // 같은 관측이 이 PC 로그 값과 이 PC 가 방금 쓴 스냅샷에 겹쳐 있다.
                    .DistinctBy(window => window.WindowMinutes)
                    .OrderBy(window => window.WindowMinutes ?? int.MaxValue);
            })];
    }

    private static IEnumerable<AdditionalQuotaWindow> ToAdditionalQuotaWindows(UsageSyncSnapshot snapshot)
    {
        if (snapshot.Quota is not { } quota)
            return [];

        // 창마다 관측 시각을 싣지만, 비어 있으면 그 스냅샷의 관측 시각으로 대신한다.
        var snapshotObservedAt = quota.ObservedAtUtc ?? snapshot.ObservedAtUtc;
        return quota.AdditionalQuotas.Select(window => new AdditionalQuotaWindow
        {
            LimitId = window.LimitId,
            LimitName = window.LimitName,
            UsagePercent = window.UsagePercent,
            ResetAt = window.ResetAt,
            WindowMinutes = window.WindowMinutes,
            ObservedAt = window.ObservedAt ?? snapshotObservedAt,
        });
    }

    private void ApplyCodexAdditionalLimits(IReadOnlyList<AdditionalQuotaWindow> windows)
    {
        _codexAdditionalSource = windows;
        CodexAdditionalLimits = CodexViewModel.BuildAdditionalLimitRows(windows, DateTimeOffset.Now, ShowAbsoluteResetTime);
    }

    // 창 길이(#272)를 함께 실어 휴대폰이 PC 와 같은 시간선을 그리게 한다.
    private static UsageSyncOpenCodeQuotaWindow CreateOpenCodeQuotaWindow(OpenCodeQuotaWindow window, TimeSpan length) =>
        new() { UsagePercent = window.UsagePercent, ResetAt = window.ResetAt, WindowMinutes = (int)length.TotalMinutes };

    internal static OpenCodeWebUsage? CreateOpenCodeWebUsage(
        UsageSyncQuotaSnapshot? quota,
        DateTimeOffset? now = null)
    {
        var usage = quota?.OpenCode;
        if (usage is null)
            return null;

        // 세 창(롤링·주간·월간)은 리셋 시각이 서로 독립적이다 — 최후 폴백으로 최대 24시간 전
        // 관측치까지 받게 되면서, 롤링 창은 아직 안 끝났어도 그 사이 주간·월간 창만 리셋된
        // 스냅샷을 그대로 보여줄 가능성이 실제로 생겼다(주말 동안 꺼져 있던 PC가 월요일 아침
        // 다른 PC 의 금요일 관측치를 받는 경우 등). 셋 중 하나라도 리셋을 지났으면 통째로 버린다 —
        // 부분적으로만 신선한 값을 조합해 보여주는 것보다, 다음 실제 조회를 기다리는 편이 낫다.
        var cutoff = now ?? DateTimeOffset.Now;
        if (usage.Rolling.ResetAt <= cutoff || usage.Weekly.ResetAt <= cutoff || usage.Monthly.ResetAt <= cutoff)
            return null;

        return new OpenCodeWebUsage
        {
            ObservedAtUtc = quota!.ObservedAtUtc,
            Rolling = CreateOpenCodeQuotaWindow(usage.Rolling),
            Weekly = CreateOpenCodeQuotaWindow(usage.Weekly),
            Monthly = CreateOpenCodeQuotaWindow(usage.Monthly),
            Product = usage.Product,
            ExtraUsageEnabled = usage.ExtraUsageEnabled,
            CreditsUsd = usage.CreditsUsd,
            // 모르는 이름(이후 버전이 늘린 상태)은 정상 갱신으로 보고 상태 줄을 감춘다. 숫자 문자열은 받지 않는다.
            Subscription = Enum.TryParse<OpenCodeGoSubscriptionStatus>(usage.Subscription, out var subscription)
                && Enum.IsDefined(subscription) && !int.TryParse(usage.Subscription, out _)
                    ? subscription
                    : OpenCodeGoSubscriptionStatus.Renews,
            PeriodEndsAt = usage.PeriodEndsAt,
        };
    }

    private static OpenCodeQuotaWindow CreateOpenCodeQuotaWindow(UsageSyncOpenCodeQuotaWindow window) =>
        new() { UsagePercent = window.UsagePercent, ResetAt = window.ResetAt };

    private static UsageSyncLocalTotals CreateLocalTotals(SessionStats stats) =>
        new()
        {
            InputTokens = stats.TotalInputTokens,
            OutputTokens = stats.TotalOutputTokens,
            CacheReadTokens = stats.TotalCacheReadTokens,
            CacheWriteTokens = stats.TotalCacheWriteTokens,
            SessionCount = stats.SessionCount,
            HourlyTokens = CopyHourlyTokens(stats.HourlyTokens),
        };

    private static UsageSyncLocalTotals CreateLocalTotals(ProviderUsageSnapshot snapshot) =>
        new()
        {
            InputTokens = snapshot.TotalInputTokens,
            OutputTokens = snapshot.TotalOutputTokens,
            CacheReadTokens = snapshot.TotalCacheReadTokens,
            CacheWriteTokens = snapshot.TotalCacheWriteTokens,
            SessionCount = snapshot.SessionCount,
            RequestCount = snapshot.RequestCount,
            HourlyTokens = CopyHourlyTokens(snapshot.HourlyTokens),
        };

    private static long[] CopyHourlyTokens(long[] source)
    {
        var copy = new long[24];
        for (var i = 0; i < copy.Length && i < source.Length; i++)
        {
            copy[i] = source[i];
        }

        return copy;
    }

    internal void ApplySyncedClaudeQuota(UsageSyncSnapshot snapshot)
    {
        if (snapshot.Quota is not { HasData: true } quota)
            return;

        ClaudeVm.HasError = false;
        ClaudeVm.ErrorMessage = "";
        ClaudeVm.HasQuotaData = true;

        ClaudeVm.ShortPercent = quota.ShortUsagePercent;
        _rawClaudeShortResetAt = quota.ShortResetAt;
        ClaudeVm.ShortReset = FormatResetLabel(quota.ShortResetAt, quota.IsShortResetEstimated);
        ClaudeVm.ShortSummary = Loc.UsageSummary(quota.ShortUsagePercent);
        ClaudeVm.ShortDepletion = "";
        ShortUsagePercent = quota.ShortUsagePercent;
        ShortResetLabel = ClaudeVm.ShortReset;
        _lastKnownShortPercent = quota.ShortUsagePercent;
        _lastKnownShortReset = ClaudeVm.ShortReset;

        ClaudeVm.LongPercent = quota.LongUsagePercent;
        _rawClaudeLongResetAt = quota.LongResetAt;
        ClaudeVm.LongReset = FormatResetLabel(quota.LongResetAt);
        ClaudeVm.LongSummary = Loc.UsageSummary(quota.LongUsagePercent);
        ClaudeVm.LongDepletion = "";
        LongUsagePercent = quota.LongUsagePercent;
        LongResetLabel = ClaudeVm.LongReset;
        _lastKnownLongPercent = quota.LongUsagePercent;
        _lastKnownLongReset = ClaudeVm.LongReset;

        // 원재료가 실려 왔으면(#353) 이 PC 언어로 문구를 만들고, 언어를 바꿀 때도 그것으로 다시 만든다.
        // 원재료가 없는 옛 PC 스냅샷이면 보낸 PC 가 만든 문구를 그대로 쓴다(언어가 바뀌어도 다음 조회까지 그대로).
        _lastClaudeExtraUsage = quota.ExtraUsage?.ToExtraUsage();
        SetClaudeExtraUsage(
            quota.ExtraUsageEnabled,
            quota.ExtraHasLimit,
            quota.ExtraUsagePercent ?? 0,
            _lastClaudeExtraUsage is { } syncedExtra ? ClaudeExtraUsageText.Describe(syncedExtra) : quota.ExtraCreditsLabel);
        SetClaudeExtraOnlyMode(ExtraUsageEnabled && ClaudeVm.ShortPercent >= 1.0);

        // 모델 한정 한도(#187)는 기본 창과 같은 조회에서 함께 온 값이라, 같은 스냅샷의 것을 그대로 쓴다
        // (Codex 처럼 출처를 따로 고를 필요가 없다). 이 필드가 없던 버전의 스냅샷이면 비어 있다.
        ClaudeVm.SetModelLimits([.. ToAdditionalQuotaWindows(snapshot)], DateTimeOffset.Now, ShowAbsoluteResetTime);

        _claudeQuotaOrigin = (snapshot.DeviceName, quota.ObservedAtUtc ?? snapshot.ObservedAtUtc);
        _claudeQuotaOriginMerged = null;
        ClaudeVm.ApiNote = _claudeQuotaOriginNote = SyncOriginLabel(_claudeQuotaOrigin.Value);
        StatusText = $"{ClaudeVm.ShortPercent:P0} used";
    }

    /// <summary>이 PC 가 "지금 열려 있는" Codex 창을 실제로 알고 있는지.</summary>
    private bool HasLiveCodexQuota() =>
        _rawCodexShortResetAt > DateTimeOffset.Now || _rawCodexLongResetAt > DateTimeOffset.Now;

    /// <summary>
    /// 다른 PC 가 관측한 Codex 할당량을 이 화면에 반영한다.
    /// 창 길이(window_minutes)까지 함께 옮겨야 시간선 마커가 제자리에 선다 —
    /// 5시간으로 가정하면 주간 창 계정에서 위치가 통째로 어긋난다.
    /// </summary>
    private void ApplySyncedCodexQuota(UsageSyncSnapshot snapshot)
    {
        if (snapshot.Quota is not { HasData: true } quota)
            return;

        CodexHasError = false;
        CodexErrorMessage = "";

        CodexPercent = quota.ShortUsagePercent;
        _rawCodexShortResetAt = quota.ShortResetAt;
        _rawCodexShortResetEstimated = quota.IsShortResetEstimated;
        CodexReset = FormatResetLabel(quota.ShortResetAt, quota.IsShortResetEstimated);
        CodexSummary = Loc.UsageSummary(quota.ShortUsagePercent);
        _rawCodexShortWindow = UsageCalculator.WindowSpan(quota.ShortWindowMinutes, TimeSpan.FromHours(5));
        CodexShortWindowLabel = Loc.CodexWindowLabel(quota.ShortWindowMinutes);

        CodexLongPercent = quota.LongUsagePercent;
        _rawCodexLongResetAt = quota.LongResetAt;
        CodexLongReset = FormatResetLabel(quota.LongResetAt);
        CodexLongSummary = Loc.UsageSummary(quota.LongUsagePercent);
        _rawCodexLongWindow = UsageCalculator.WindowSpan(quota.LongWindowMinutes, TimeSpan.FromDays(7));
        CodexLongWindowLabel = Loc.CodexWindowLabel(quota.LongWindowMinutes);
        IsCodexLongVisible = quota.HasLongWindow;

        if (PlanLabels.Codex(quota.PlanType) is { Length: > 0 } planLabel)
            CodexPlanLabel = planLabel;

        _codexQuotaOrigin = (snapshot.DeviceName, quota.ObservedAtUtc ?? snapshot.ObservedAtUtc);
        CodexDataSource = SyncOriginLabel(_codexQuotaOrigin.Value);
    }

    /// <summary>"○○ PC 값 · N분 전" 출처 문구를 현재 언어로 만든다.</summary>
    private static string SyncOriginLabel((string Device, DateTimeOffset ObservedAt) origin) =>
        Loc.UsageSyncQuotaFromDevice(origin.Device, UsageCalculator.FormatObservedAt(origin.ObservedAt, DateTimeOffset.Now));

    /// <summary>Codex 출처 문구 — 다른 PC 값이면 그 출처, 아니면 이 PC 의 출처에 병합 기기 수를 덧붙인다.</summary>
    private string BuildCodexDataSource() =>
        WithSyncNote(_codexQuotaOrigin is { } origin ? SyncOriginLabel(origin) : CodexVm.DataSource, _codexDataSourceMergedTotals);

    /// <summary>
    /// 다른 PC 값의 출처 문구를 현재 언어로 다시 만든다(#141). 문구는 조회 때 완성된 문장으로 담기므로, 언어를 바꾸면
    /// 다음 조회(최대 2분)까지 옛 언어로 남았다. 화면의 문구가 그 사이 다른 안내로 바뀌었으면 그대로 둔다.
    /// </summary>
    internal void RefreshSyncOriginLabels()
    {
        if (_claudeQuotaOrigin is { } claudeOrigin && ClaudeVm.ApiNote == _claudeQuotaOriginNote)
            ClaudeVm.ApiNote = _claudeQuotaOriginNote = WithSyncNote(SyncOriginLabel(claudeOrigin), _claudeQuotaOriginMerged);
        if (CodexDataSource == _codexDataSourceText)
            CodexDataSource = _codexDataSourceText = BuildCodexDataSource();
    }

    private static string ClassifyClaudeApiError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
            return "";
        if (error == UsageApiService.NoTokenError)
            return "missing_token";
        if (error.Contains("429", StringComparison.OrdinalIgnoreCase))
            return "rate_limit";
        if (error.Contains("403", StringComparison.OrdinalIgnoreCase))
            return "permission";
        return "api_error";
    }

    private static string ClassifyProviderError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
            return "";
        if (UsageCalculator.IsNoUsageInformational(error, UsageProviderKind.Codex) ||
            UsageCalculator.IsNoUsageInformational(error, UsageProviderKind.OpenCode))
            return "no_usage";
        return "source_error";
    }

    private static string TokenOrDash(long tokens) =>
        tokens > 0 ? UsageCalculator.FormatTokenShort(tokens) : Loc.QuotaUnknownMark;

    private static string RequestCountOrDash(int count) =>
        count > 0
            ? Loc.CurrentLang == "ko" ? $"{count}회" : $"{count} req"
            : "—";

    private static string WithSyncNote(string text, UsageSyncMergedLocalTotals? merged)
    {
        if (merged is not { DeviceCount: > 1 })
            return text;

        var note = Loc.UsageSyncMergedDevices(merged.DeviceCount);
        return string.IsNullOrWhiteSpace(text) ? note : $"{text} · {note}";
    }

    /// <summary>
    /// 병합 합계를 화면 값으로 쓸지 여부.
    /// DeviceCount 는 "사용량이 있는 기기" 수라, &gt; 1 을 요구하면 이 PC 에 로컬 사용량이 없을 때
    /// (예: OpenCode 를 다른 PC 에서만 쓰는 경우) 다른 PC 값이 통째로 버려져
    /// HideInactiveProviders 와 맞물려 공급자 섹션이 아예 사라진다.
    /// 기기가 1대뿐이고 그게 이 PC 라면 병합값 = 로컬값이므로 그대로 써도 결과가 같다.
    /// </summary>
    internal static bool HasMergedDeviceTotals(UsageSyncMergedLocalTotals? merged) =>
        merged is { HasData: true };

    /// <summary>
    /// Claude 섹션을 화면에 남길지 여부.
    /// 받아 둔 공식 할당량(<paramref name="hasQuotaData"/>)과 유료 구독 중이라는 사실
    /// (<paramref name="isSubscribed"/>, ~/.claude/.credentials.json 의 subscriptionType)도
    /// "보여 줄 것이 있다" 로 친다. 오늘 아직 Claude 를 쓰지 않은 아침에는 오늘 토큰도 0 이고
    /// 5시간 창 사용률도 0% 라, 이 둘을 빼면 게이지 값(0%)을 손에 들고도 HideInactiveProviders 와
    /// 맞물려 섹션이 통째로 사라진다 — 구독자에게는 "0% 남았다"가 아니라 "Claude 가 없다"로 보인다.
    /// </summary>
    internal static bool IsClaudeSectionActive(
        bool isEnabled,
        bool hideInactive,
        long todayTokens,
        double shortPercent,
        bool hasQuotaData,
        bool isSubscribed,
        bool hasError) =>
        isEnabled && (!hideInactive
            || todayTokens > 0
            || shortPercent > 0
            || hasQuotaData
            || isSubscribed
            || hasError);

    /// <summary>
    /// Codex 섹션을 화면에 남길지 여부.
    /// 5시간 창 사용률만 보던 종전 판정에, 주간 창 사용률(<paramref name="longPercent"/>)·아직 살아 있는 창을
    /// 알고 있다는 사실(<paramref name="hasQuotaData"/>)·유료 ChatGPT 구독(<paramref name="isSubscribed"/>)을
    /// 함께 근거로 인정한다. 구독 여부는 반드시 <see cref="CodexUsageMonitor.GetCurrentPlanType"/>(지금 로그인된
    /// 계정)에서 와야 한다 — 세션 로그의 <c>rate_limits.plan_type</c> 은 날짜와 무관하게 남아 로그아웃 뒤에도
    /// 사라지지 않으므로, 그 값으로 판정하면 해지·로그아웃한 PC 에서 섹션이 영영 접히지 않는다.
    /// Codex 의 5시간 창은 리셋이 지나면 통째로 버려져(<c>CodexUsageMonitor.DropExpiredWindows</c>) 0% 가 되므로,
    /// 오늘 Codex 를 쓰지 않은 날에는 주간 창 21% 와 <c>ChatGPT Plus</c> 배지를 손에 들고도 종전 판정이 거짓이었다.
    /// </summary>
    internal static bool IsCodexSectionActive(
        bool isEnabled,
        bool hideInactive,
        bool hasTodayUsage,
        double shortPercent,
        double longPercent,
        bool hasQuotaData,
        bool isSubscribed,
        bool hasError) =>
        isEnabled && (!hideInactive
            || hasTodayUsage
            || shortPercent > 0
            || longPercent > 0
            || hasQuotaData
            || isSubscribed
            || hasError);

    /// <summary>
    /// Codex 요금제 원문(<c>rate_limits.plan_type</c> 또는 id_token 의 <c>chatgpt_plan_type</c>: "plus"·"pro"·"free" …)이
    /// 유료 구독을 가리키는지. 값이 없으면(로그아웃·API 키 모드·필드 부재) 구독으로 치지 않는다 —
    /// <see cref="IsPaidClaudeSubscription"/> 와 같은 규칙이다. "guest"(로그인하지 않은 체험)도 무료로 본다.
    /// </summary>
    internal static bool IsPaidCodexSubscription(string? planType) =>
        !string.IsNullOrWhiteSpace(planType)
        && !string.Equals(planType, "free", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(planType, "guest", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// OpenCode 섹션을 화면에 남길지 여부.
    /// 동기화로 받아 온 공식 할당량(<paramref name="hasWebQuota"/>)과, 그 값이 시효를 넘겨 갱신을 기다리는
    /// 중이라는 안내(<paramref name="hasStaleSyncedQuota"/>)도 "보여 줄 것이 있다" 로 친다.
    /// 이 PC 에서 OpenCode 를 쓰지 않는 사용자는 오늘 토큰도 이번 달 기록도 없어 나머지 조건이 모두 거짓이라,
    /// 이 둘을 빼면 다른 PC 의 게이지를 손에 들고도 HideInactiveProviders 와 맞물려 섹션이 통째로 사라진다.
    /// </summary>
    internal static bool IsOpenCodeSectionActive(
        bool isEnabled,
        bool hideInactive,
        int requestCount,
        bool hasPeriodUsage,
        bool hasWebQuota,
        bool hasStaleSyncedQuota,
        bool hasError) =>
        isEnabled && (!hideInactive
            || requestCount > 0
            || hasPeriodUsage
            || hasWebQuota
            || hasStaleSyncedQuota
            || hasError);

    private async Task RefreshClaudeAsync()
    {
        // FileSystemWatcher 미감지 폴백: 정기 새로고침마다 orgUuid 변경 여부와 구독 상태를 확인한다.
        // CredentialService 는 생성 시점에 ~/.claude 가 있어야 감시를 시작하므로, Claude Code 를 한 번도
        // 쓰지 않은 PC 에서 트레이가 먼저 뜨면 이후 로그인해도 변경 이벤트가 오지 않는다(#154).
        UpdateClaudeSubscription();
        var currentOrgUuid = CurrentClaudeOrgUuid();
        if (currentOrgUuid != _lastKnownOrgUuid)
        {
            _lastKnownOrgUuid = currentOrgUuid;
            _history.SetScope(UsageProviderKind.Claude, currentOrgUuid);
            _apiRetryAfter = DateTimeOffset.MinValue;
            _api.ResetFailureBackoff();
            // 모델 한정 한도는 계정마다 다르다 — 새 계정 조회가 실패해도 이전 계정의 행이 남지 않게 비운다.
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                ClaudeVm.SetModelLimits([], DateTimeOffset.Now, ShowAbsoluteResetTime));
        }

        bool skipApi = DateTimeOffset.UtcNow < _apiRetryAfter;

        try
        {
            UsageResponse? usage = null;
            if (!skipApi)
            {
                usage = await _api.FetchUsageAsync();
                RawApiResponse = _api.LastRawResponse;
                if (_api.LastRetryAfterSeconds > 0)
                    _apiRetryAfter = DateTimeOffset.UtcNow.AddSeconds(_api.LastRetryAfterSeconds);
                _claudeBlockLog.Observe(_api.LastError, _api.LastRetryAfterSeconds, DateTimeOffset.UtcNow);
            }
            // 트랜스크립트 스캔은 파일 I/O라 수백 ms 이상 걸린다. RefreshAsync 는 UI 스레드에서
            // 시작될 수 있으므로(계정 전환 직후 등) 반드시 스레드풀로 밀어낸다.
            var sessionStats = await Task.Run(_session.ScanTodayUsage);
            var syncErrorKind = skipApi ? "api_skipped" : ClassifyClaudeApiError(_api.LastError);
            var claudeModelLimits = ReadClaudeModelLimits(usage);
            var claudeQuotaCandidates = TrySyncClaudeUsage(
                currentOrgUuid,
                usage,
                claudeModelLimits,
                sessionStats,
                syncErrorKind,
                out var mergedClaudeTotals);
            var hasMergedClaudeTotals = HasMergedDeviceTotals(mergedClaudeTotals);
            var displayInputTokens = hasMergedClaudeTotals ? mergedClaudeTotals!.InputTokens : sessionStats.TotalInputTokens;
            var displayOutputTokens = hasMergedClaudeTotals ? mergedClaudeTotals!.OutputTokens : sessionStats.TotalOutputTokens;
            var displayCacheReadTokens = hasMergedClaudeTotals ? mergedClaudeTotals!.CacheReadTokens : sessionStats.TotalCacheReadTokens;
            var displayCacheWriteTokens = hasMergedClaudeTotals ? mergedClaudeTotals!.CacheWriteTokens : sessionStats.TotalCacheWriteTokens;
            var displaySessionCount = hasMergedClaudeTotals ? mergedClaudeTotals!.SessionCount : sessionStats.SessionCount;
            var displayHourlyTokens = hasMergedClaudeTotals ? mergedClaudeTotals!.HourlyTokens : sessionStats.HourlyTokens;

            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                TodayInputTokens  = displayInputTokens;
                TodayOutputTokens = displayOutputTokens;
                TodayCacheRead    = displayCacheReadTokens;
                TodayCacheWrite   = displayCacheWriteTokens;
                SessionsLabel     = Loc.Sessions(displaySessionCount);
                ApplySessionList(sessionStats.Sessions, displaySessionCount);

                _history.RecordToday(displayInputTokens, displayOutputTokens,
                    displayCacheReadTokens, displayCacheWriteTokens,
                    displaySessionCount);
                
                // 히스토리와 시간대별 차트는 항상 Claude 기준
                HistoryData = _history.GetLast(7);
                HourlyTokens = displayHourlyTokens;

                TodayCostLabel = CalcCostLabel(displayInputTokens,
                    displayOutputTokens,
                    displayCacheReadTokens,
                    displayCacheWriteTokens);
                HasRateLimitHit   = sessionStats.HasRateLimitHit;
                RateLimitInfo     = sessionStats.RateLimitResetTime ?? "";

                if (NotificationsEnabled && NotifyRateLimit &&
                    sessionStats.HasRateLimitHit && !_prevHadRateLimit)
                {
                    _notifier.ShowRateLimitAlert(NtfyTopicEffective, accountId: CurrentClaudeOrgUuid(),
                        eventAt: sessionStats.RateLimitAt, pushAccount: ClaudePushAccount(),
                        resetAt: sessionStats.RateLimitResetAt);
                }
                _prevHadRateLimit = sessionStats.HasRateLimitHit;

                if (usage?.FiveHour != null || usage?.SevenDay != null)
                {
                    if (CreateClaudeQuotaSnapshot(usage, claudeModelLimits) is { } succeeded)
                        _lastClaudeQuota.Save(currentOrgUuid, succeeded, DateTimeOffset.UtcNow);
                    ClaudeVm.HasError = false;
                    ClaudeVm.ErrorMessage = "";
                    ClaudeVm.ApiNote = "";
                    ClaudeVm.HasQuotaData = true;
                    // OAuth-not-allowed 가 해소된 첫 성공 → 첫감지 시각 클리어
                    ClearOAuthNotAllowedFirstSeenIfNeeded();

                    if (usage.FiveHour != null && usage.FiveHour.UsagePercent < 1.0)
                    {
                        HasRateLimitHit = false;
                        RateLimitInfo = "";
                    }

                    if (usage!.FiveHour != null)
                    {
                        var newPercent = usage.FiveHour.UsagePercent;
                        // 초기화 알림의 사건 식별자로 쓸 "끝난 창" 의 리셋 시각 — 아래에서 새 창의 값으로 덮어쓰기 전에 붙잡아 둔다(#175).
                        var endedWindowResetAt = _rawClaudeShortResetAt;
                        _rawClaudeShortResetAt = usage.FiveHour.ResetsAtParsed;
                        ClaudeVm.ShortReset = FormatResetLabel(_rawClaudeShortResetAt);
                        ClaudeVm.ShortSummary = Loc.UsageSummary(newPercent);
                        ClaudeVm.ShortDepletion = CalcDepletionLabel(usage.FiveHour);

                        // 조기 소진 푸시 알림: 예상 소진 시각이 이전보다 당겨졌을 때만 발송
                        if (NotificationsEnabled && !string.IsNullOrEmpty(ClaudeVm.ShortDepletion))
                        {
                            var currentReset = usage.FiveHour.ResetsAtParsed;
                            if (currentReset.HasValue)
                            {
                                var windowStart = currentReset.Value - TimeSpan.FromHours(5);
                                var elapsed = DateTimeOffset.Now - windowStart;
                                if (elapsed.TotalMinutes >= 5)
                                {
                                    double ratePerHour = usage.FiveHour.UsagePercent / elapsed.TotalHours;
                                    if (ratePerHour > 0)
                                    {
                                        double hoursToFull = (1.0 - usage.FiveHour.UsagePercent) / ratePerHour;
                                        var depletionAt = DateTimeOffset.Now.AddHours(hoursToFull).ToLocalTime();

                                        if (!_lastNotifiedEarlyDepletionAt.HasValue || depletionAt < _lastNotifiedEarlyDepletionAt.Value)
                                        {
                                            _notifier.ShowEarlyExhaustionAlert(
                                                depletionAt,
                                                currentReset.Value,
                                                NtfyTopicEffective,
                                                accountId: CurrentClaudeOrgUuid(),
                                                pushAccount: ClaudePushAccount());
                                        }
                                        // 조기 소진 예상이 늦춰졌더라도 기준 시각은 업데이트(다음 비교 기준)
                                        _lastNotifiedEarlyDepletionAt = depletionAt;
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 조기 소진 예상이 사라졌으면 초기화
                            _lastNotifiedEarlyDepletionAt = null;
                        }
                        _prevShortDepletion = ClaudeVm.ShortDepletion;

                        if (NotificationsEnabled && _prevShortPercent >= 0)
                        {
                            CheckThresholds(newPercent, ClaudeVm.ShortReset, NtfyTopicEffective, endedWindowResetAt);
                        }

                        ClaudeVm.ShortPercent = newPercent;
                        _prevShortPercent = newPercent;
                        _lastKnownShortPercent = newPercent;
                        _lastKnownShortReset = ClaudeVm.ShortReset;
                        
                        // Compatibility for legacy bindings if any
                        ShortUsagePercent = newPercent;
                        ShortResetLabel = ClaudeVm.ShortReset;
                    }

                    if (usage.SevenDay != null)
                    {
                        ClaudeVm.LongPercent    = usage.SevenDay.UsagePercent;
                        _rawClaudeLongResetAt = usage.SevenDay.ResetsAtParsed;
                        ClaudeVm.LongReset      = FormatResetLabel(_rawClaudeLongResetAt);
                        ClaudeVm.LongSummary    = Loc.UsageSummary(ClaudeVm.LongPercent);
                        ClaudeVm.LongDepletion  = CalcLongDepletionLabel(usage.SevenDay);
                        _lastKnownLongPercent = ClaudeVm.LongPercent;
                        _lastKnownLongReset = ClaudeVm.LongReset;
                        
                        LongUsagePercent = ClaudeVm.LongPercent;
                        LongResetLabel = ClaudeVm.LongReset;
                    }

                    // 모델 한정 한도(#187) — 비어 있으면 "지금 걸린 모델 한도 없음"이므로 그대로 비운다.
                    ClaudeVm.SetModelLimits(claudeModelLimits, DateTimeOffset.Now, ShowAbsoluteResetTime);

                    _lastClaudeExtraUsage = usage.ExtraUsage;
                    if (usage.ExtraUsage is { IsEnabled: true } eu)
                    {
                        var extraHasLimit = eu.MonthlyLimit.HasValue;
                        // 켜짐·꺼짐 모두 같은 계산(#351) — 상태만 바뀌었는데 게이지가 달라지지 않게.
                        SetClaudeExtraUsage(true, extraHasLimit, ClaudeExtraUsageText.Percent(eu), ClaudeExtraUsageText.Describe(eu));

                        if (_prevExtraPercent < 0) _prevExtraPercent = ExtraUsagePercent;
                    }
                    else
                    {
                        // 켠 적 있는 계정이면 꺼져 있어도 금액과 이유를 보인다(#351). 알림·전용 모드는 켜져 있을 때만.
                        SetClaudeExtraUsage(false,
                            usagePercent: ClaudeExtraUsageText.Percent(usage.ExtraUsage),
                            creditsLabel: ClaudeExtraUsageText.Describe(usage.ExtraUsage));
                    }

                    if (ExtraUsageEnabled && ClaudeVm.ShortPercent >= 1.0)
                    {
                        SetClaudeExtraOnlyMode(true);
                        StatusText = Loc.ExtraUsageExhausted;
                    }
                    else if (ClaudeVm.ShortPercent < 0.5)
                    {
                        SetClaudeExtraOnlyMode(false);
                        StatusText = $"{ClaudeVm.ShortPercent:P0} used";
                    }
                    else if (!IsExtraOnlyMode)
                    {
                        // 창이 끝나 표시만 내려간 뒤의 첫 성공 조회 — 끝난 창의 알림 비교는 위에서 끝났다(#375).
                        ExtraAlertsArmed = false;
                        StatusText = $"{ClaudeVm.ShortPercent:P0} used";
                    }

                    ClaudeVm.ApiNote = WithSyncNote(ClaudeVm.ApiNote, mergedClaudeTotals);
                }
                else if (claudeQuotaCandidates.Fresh is { } syncedClaudeQuota)
                {
                    ApplySyncedClaudeQuota(syncedClaudeQuota);
                    _claudeQuotaOriginMerged = mergedClaudeTotals;
                    ClaudeVm.ApiNote = _claudeQuotaOriginNote = WithSyncNote(ClaudeVm.ApiNote, mergedClaudeTotals);
                }
                else if (skipApi || _api.LastError != null)
                {
                    // 로컬 API 도 실패했고 신선한 동기화 값도 없다. 최후 폴백(24시간 이내 관측 중 창이
                    // 아직 유효한 것, UsageSyncService.IsQuotaWindowStillActive)이 있으면 그 값을 게이지에
                    // 쓰고, 없으면 이 PC 가 마지막으로 성공했던 값을 유지한다 — 어느 쪽이든 아래 에러
                    // 분류는 항상 실행한다. 최후 폴백으로 %가 채워졌다고 로그인 필요·권한 거부 같은
                    // 실제 문제까지 가려서는 안 된다(폴백은 숫자만 채울 뿐 에러 상태를 대체하지 않는다).
                    if (claudeQuotaCandidates.LastResort is { } lastResortClaudeQuota)
                    {
                        ApplySyncedClaudeQuota(lastResortClaudeQuota);
                    }
                    else if (!_lastKnownShortPercent.HasValue && !_lastKnownLongPercent.HasValue
                             && _lastClaudeQuota.TryLoad(currentOrgUuid, DateTimeOffset.UtcNow) is { } cachedClaudeQuota)
                    {
                        // 재시작 직후라 이번 실행에서 성공한 값이 아직 없다 — 디스크에 남긴 마지막 성공 값을 같은 규칙으로 쓴다(#99).
                        ApplySyncedClaudeQuota(cachedClaudeQuota);
                    }
                    else
                    {
                        // 마지막으로 성공한 값이 있으면 유지하고, 한 번도 없으면 0% 로 단정하지 않는다.
                        ClaudeVm.HasQuotaData = _lastKnownShortPercent.HasValue || _lastKnownLongPercent.HasValue;

                        ClaudeVm.ShortPercent = _lastKnownShortPercent ?? 0;
                        ClaudeVm.ShortReset   = _lastKnownShortReset;
                        ClaudeVm.ShortSummary = _lastKnownShortPercent is { } shortPct
                            ? Loc.UsageSummary(shortPct)
                            : Loc.UsageSummaryUnknown;
                        ClaudeVm.LongPercent  = _lastKnownLongPercent ?? 0;
                        ClaudeVm.LongReset    = _lastKnownLongReset;
                        ClaudeVm.LongSummary  = _lastKnownLongPercent is { } longPct
                            ? Loc.UsageSummary(longPct)
                            : Loc.UsageSummaryUnknown;
                    }

                    // 403 permission_error: 두 가지 케이스로 세분
                    //   (a) "currently not allowed for this organization" — 신규 계정 검증/조직 OAuth 미활성 (일시적, 24h내 자동 해소 가능성)
                    //   (b) 그 외 permission_error — 영구적 권한 부족 (워크스페이스 설정 필요 등)
                    bool isPermissionDenied = IsPermissionDeniedError(_api.LastError);

                    bool isOAuthNotAllowed = isPermissionDenied
                        && UsageApiService.IsOAuthNotAllowed(_api.LastError);

                    // 쿨다운 판정은 호출 "후" _apiRetryAfter 기준으로 — 첫 429부터 즉시 회색 톤 라우팅
                    bool isCooldown = _apiRetryAfter > DateTimeOffset.UtcNow;

                    // 만료 토큰으로 401 을 받았고 갱신도 실패한 상태 — 원문("OAuth access token has expired")
                    // 대신 갱신이 막힌 이유와 다음 재시도 시각을 안내한다(#177).
                    var refreshFailure = _api.LastError?.StartsWith("HTTP 401", StringComparison.Ordinal) == true
                        ? _credentials.RefreshFailure
                        : null;

                    if (refreshFailure is not null)
                    {
                        ClearOAuthNotAllowedFirstSeenIfNeeded();
                        var retryAt = refreshFailure.RetryAtUtc.ToLocalTime().ToString("HH:mm");
                        if (refreshFailure.Kind == TokenRefreshFailureKind.Rejected)
                        {
                            ClaudeVm.HasError = true;
                            SetClaudeNeedsLogin(true);
                            ClaudeVm.ErrorMessage = Loc.ClaudeTokenRefreshRejected;
                            ClaudeVm.ApiNote = "";
                        }
                        else
                        {
                            ClaudeVm.HasError = false;
                            ClaudeVm.ErrorMessage = "";
                            ClaudeVm.ApiNote = refreshFailure.Kind == TokenRefreshFailureKind.RateLimited
                                ? Loc.ClaudeTokenRefreshRateLimited(retryAt)
                                : Loc.ClaudeTokenRefreshRetrying(retryAt);
                        }
                    }
                    else if (isPermissionDenied)
                    {
                        ClaudeVm.HasError = false;
                        ClaudeVm.ErrorMessage = "";
                        if (isOAuthNotAllowed)
                        {
                            ClaudeVm.ApiNote = ResolveOAuthNotAllowedNote();
                        }
                        else
                        {
                            // 다른 종류의 permission_error → OAuth-not-allowed 추적 상태가 있다면 정리
                            ClearOAuthNotAllowedFirstSeenIfNeeded();
                            ClaudeVm.ApiNote = Loc.ApiPermissionDeniedNote;
                        }
                    }
                    else if (isCooldown)
                    {
                        // 일시 제한은 에러 아닌 안내로만 — 빨간 박스 대신 회색 톤 자동 재시도 안내
                        ClaudeVm.HasError = false;
                        ClaudeVm.ErrorMessage = "";
                        ClaudeVm.ApiNote = Loc.ApiCooldownNote(_apiRetryAfter.ToLocalTime().ToString("HH:mm"));
                        // 쿨다운은 OAuth-not-allowed 와 무관 — 추적 상태 유지(클리어하지 않음)
                    }
                    else
                    {
                        ClaudeVm.HasError = true;
                        // 토큰 자체가 없어 네트워크 호출 전에 실패한 경우 — 막연한 원문 대신 로그인 안내로.
                        SetClaudeNeedsLogin(_api.LastError == UsageApiService.NoTokenError);
                        ClaudeVm.ErrorMessage = ClaudeVm.NeedsLogin
                            ? Loc.NoToken
                            : _api.LastError != null
                                ? ParseFriendlyError(_api.LastError)
                                : Loc.RateLimited;
                        ClaudeVm.ApiNote = "";
                        // 다른 종류의 에러로 전이 → 추적 상태 정리
                        ClearOAuthNotAllowedFirstSeenIfNeeded();
                    }
                }

                // 사용량·리셋 시각 반영 직후 시간 진행률(마커/초과 폭)을 함께 갱신 — 성공·캐시 폴백 모두 커버.
                // 마지막 성공 값을 그대로 둔 경우 그 창이 이미 끝났을 수 있다(#372) — 먼저 내린다.
                var refreshedAt = DateTimeOffset.Now;
                DropEndedClaudeWindows(refreshedAt);
                RecomputeClaudeTimeProgress(refreshedAt);
            });
        }
        catch (Exception ex)
        {
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                ClaudeVm.HasError = true;
                SetClaudeNeedsLogin(false);
                ClaudeVm.ErrorMessage = ex.Message;
                ClaudeVm.ApiNote = "";
                UpdateOverallStatus();
            });
        }
        finally
        {
        }
    }

    /// <summary>
    /// 모델 한정 한도(#187)는 문서화되지 않은 <c>limits[]</c> 에서 온다. 읽다가 예상 못 한 예외가 나도
    /// 기본 5시간·7일 게이지와 동기화까지 함께 실패하지 않도록, 이 부가 정보만 빈 목록으로 내려놓는다.
    /// </summary>
    private static IReadOnlyList<AdditionalQuotaWindow> ReadClaudeModelLimits(UsageResponse? usage)
    {
        if (usage is null)
            return [];

        try
        {
            return ClaudeModelLimits.Read(usage, DateTimeOffset.UtcNow);
        }
        catch (Exception ex)
        {
#if DEBUG
            Debug.WriteLine($"[MainViewModel] Claude model limits skipped: {ex}");
#endif
            GC.KeepAlive(ex);
            return [];
        }
    }

    // 403 + "currently not allowed" 가 처음 감지된 시각을 settings 에 보관해두고,
    // 24h 이상 지속되면 안내문을 에스컬레이션 톤으로 전환한다.
    // settings 디스크 쓰기는 상태 전이(미감지→감지) 시 1회만 — 폴링마다 매번 쓰지 않음.
    private string ResolveOAuthNotAllowedNote()
    {
        var nowUtc = DateTime.UtcNow;
        DateTime firstSeen;
        if (_settingsService.Load().OAuthNotAllowedFirstSeenUtc is DateTime existing)
        {
            // 이전 버전이 히스토리 첫날로 추정해 둔 값도 마지막 성공 시각보다 이를 수 없다(#372).
            firstSeen = _lastClaudeQuota.TryGetLastObservedAtUtc(CurrentClaudeOrgUuid())?.UtcDateTime is { } lastSuccess
                        && lastSuccess > existing && lastSuccess < nowUtc
                ? lastSuccess
                : existing;
        }
        else
        {
            // 첫 감지 — history 에 24h+ 전 기록이 있으면 사용자가 이미 그만큼 앱을 써온 셈이므로
            // firstSeen 을 가장 오래된 history 시점으로 추정해 즉시 에스컬레이션 톤으로 진입.
            // 신규 사용자(history 비어있음 / 24h 미만)는 nowUtc 로 잡아 기존 유예 톤 유지.
            firstSeen = EstimateOAuthNotAllowedFirstSeenUtc(nowUtc);
            var seen = firstSeen;
            _settingsService.Update(settings =>
            {
                settings.OAuthNotAllowedFirstSeenUtc ??= seen;
                return settings;
            });
        }

        var elapsed = nowUtc - firstSeen;
        if (elapsed >= TimeSpan.FromHours(24))
        {
            return Loc.ApiOAuthNotAllowedEscalatedNote(Loc.ElapsedDurationLabel(elapsed));
        }
        return Loc.ApiOAuthNotAllowedNote;
    }

    // 403 이 처음 보인 시각을 모를 때 추정한다. 이 계정이 마지막으로 조회에 성공한 시각이 남아 있으면 막힌 것은 그 뒤다(#372) —
    // 구독 결제가 끊겨 막힌 오래된 사용자를 히스토리 첫날부터 막혀 있던 것으로 보면 "90일째" 가 된다.
    // 성공 기록이 없으면 history 의 가장 오래된 사용 기록이 24h+ 전일 때 그 시점(처음부터 막혀 있던 사용자), 아니면 nowUtc.
    private DateTime EstimateOAuthNotAllowedFirstSeenUtc(DateTime nowUtc)
    {
        var orgUuid = CurrentClaudeOrgUuid();
        DateTime? earliestHistoryUtc = null;
        try
        {
            var entries = _history.GetLast(UsageProviderKind.Claude, orgUuid, AppConstants.HistoryRetentionDays);
            var earliestStr = entries.Count == 0 ? null : entries.Min(s => s.Date);
            // history Date 는 "yyyy-MM-dd" — 자정 UTC 로 환산해 보수적으로 추정.
            if (!string.IsNullOrEmpty(earliestStr) && DateTime.TryParseExact(earliestStr, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var earliestUtc))
            {
                earliestHistoryUtc = earliestUtc;
            }
        }
        catch (Exception ex)
        {
#if DEBUG
            System.Diagnostics.Debug.WriteLine($"[MainViewModel] EstimateOAuthNotAllowedFirstSeenUtc failed: {ex.Message}");
#endif
            GC.KeepAlive(ex);
        }
        var lastSuccessUtc = _lastClaudeQuota.TryGetLastObservedAtUtc(orgUuid)?.UtcDateTime;
        return EstimateOAuthNotAllowedFirstSeenUtc(nowUtc, lastSuccessUtc, earliestHistoryUtc);
    }

    internal static DateTime EstimateOAuthNotAllowedFirstSeenUtc(DateTime nowUtc, DateTime? lastSuccessUtc, DateTime? earliestHistoryUtc)
    {
        if (lastSuccessUtc is { } lastSuccess)
            return lastSuccess < nowUtc ? lastSuccess : nowUtc;
        if (earliestHistoryUtc is { } earliest && earliest <= nowUtc.AddHours(-24))
            return earliest;
        return nowUtc;
    }

    // OAuth-not-allowed 추적 상태를 정리한다. 값이 이미 null 이면 디스크 I/O 생략.
    private void ClearOAuthNotAllowedFirstSeenIfNeeded()
    {
        _settingsService.Update(settings =>
        {
            if (settings.OAuthNotAllowedFirstSeenUtc is null) return null;
            settings.OAuthNotAllowedFirstSeenUtc = null;
            return settings;
        });
    }

    private async Task RefreshCodexInternalAsync()
    {
        var codexName = UsageProviderKind.DisplayName(UsageProviderKind.Codex);

        // Claude(CheckThresholds)와 같이 저장된 설정의 임계값을 따른다. 알림이 꺼져 있으면 읽을 필요가 없다.
        IReadOnlyCollection<int> thresholds = NotificationsEnabled
            ? _settingsService.Load().Thresholds
            : Array.Empty<int>();

        await CodexVm.RefreshAsync(
            ShowAbsoluteResetTime,
            NtfyTopicEffective,
            NotificationsEnabled,
            NotifyOnQuotaReset,
            thresholds,
            (threshold, windowLabel, resetLabel, topic, windowResetAt) =>
                _notifier.ShowUsageAlert(threshold, windowLabel, resetLabel, topic,
                    codexName,
                    ThresholdToPriority(threshold),
                    windowResetAt: windowResetAt,
                    accountId: CodexUsageMonitor.GetCurrentAccountIdentity(),
                    pushAccount: CodexPushAccount()),
            endedWindowResetAt => _notifier.ShowQuotaResetAlert(NtfyTopicEffective, codexName,
                accountId: CodexUsageMonitor.GetCurrentAccountIdentity(),
                endedWindowResetAt: endedWindowResetAt,
                pushAccount: CodexPushAccount()));

        var sync = TrySyncProviderSnapshot(UsageProviderKind.Codex, CodexVm.LastSnapshot);
        var mergedTotals = sync.MergedTotals;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            CodexPercent = CodexVm.Percent;
            _rawCodexShortResetAt = CodexVm.RawShortResetAt;
            _rawCodexShortResetEstimated = CodexVm.RawShortResetEstimated;
            CodexReset = CodexVm.Reset;
            _codexQuotaOrigin = null;
            CodexDataSource = CodexVm.DataSource;
            CodexHasError = CodexVm.HasError;
            CodexErrorMessage = CodexVm.ErrorMessage;
            CodexNeedsSignIn = CodexVm.NeedsSignIn;
            CodexSummary = CodexVm.Summary;
            CodexLongPercent = CodexVm.LongPercent;
            _rawCodexLongResetAt = CodexVm.RawLongResetAt;
            _rawCodexShortWindow = UsageCalculator.WindowSpan(CodexVm.RawShortWindowMinutes, TimeSpan.FromHours(5));
            _rawCodexLongWindow = UsageCalculator.WindowSpan(CodexVm.RawLongWindowMinutes, TimeSpan.FromDays(7));
            CodexLongReset = CodexVm.LongReset;
            CodexLongSummary = CodexVm.LongSummary;
            IsCodexLongVisible = CodexVm.IsLongVisible;
            CodexPlanLabel = CodexVm.PlanLabel;
            _isCodexSubscribed = IsPaidCodexSubscription(CodexUsageMonitor.GetCurrentPlanType());
            CodexShortWindowLabel = CodexVm.ShortWindowLabel;
            CodexLongWindowLabel = CodexVm.LongWindowLabel;

            // 이 PC 에 지금 창을 설명하는 데이터가 없으면(오늘 요청이 없거나 로그의 창이 이미 끝남)
            // 다른 PC 가 올린 최신 할당량으로 채운다. Codex 의 rate_limits 는 계정 단위라 그대로 옮겨도 맞다.
            // 신선도 기준(UsageSyncApiTtl)을 넘겼어도 창이 아직 리셋 전이면 24시간 이내 관측치를
            // 최후 폴백으로 쓴다(UsageSyncQuotaCandidates.Selected) — 두 PC 가 동시에 조회 실패·백오프에
            // 걸리면 짧은 신선도 기준만으로는 공백이 생긴다.
            if (!HasLiveCodexQuota() && sync.Quota.Selected is { } syncedCodexQuota)
            {
                ApplySyncedCodexQuota(syncedCodexQuota);

                // ApplySyncedCodexQuota 는 자기 안에서 CodexHasError 를 무조건 false 로 지운다.
                // 최후 폴백 창을 24시간까지 넓히면서, 로컬이 실제로 로그인 필요·읽기 실패인 경우까지
                // 최대 하루 가까이 가릴 위험이 커졌다 — Claude 의 bb6d031 자체 리뷰 수정과 같은 이유로,
                // 폴백은 숫자만 채울 뿐 이 PC 의 실제 에러 상태를 대체해서는 안 된다.
                if (CodexVm.HasError)
                {
                    CodexHasError = true;
                    CodexErrorMessage = CodexVm.ErrorMessage;
                }
            }

            ApplyCodexAdditionalLimits(SelectCodexAdditionalQuotas(CodexVm.LastSnapshot, sync.Snapshots, DateTimeOffset.Now));
            // Direct API 로 읽지 못한 PC 도 같은 계정 PC 가 읽은 크레딧 잔액을 보인다(#353).
            CodexVm.ApplyCredits(SelectCodexCredits(CodexVm.LastSnapshot, sync.Snapshots, DateTimeOffset.Now));
            RecomputeCodexTimeProgress(DateTimeOffset.Now);
            CodexInputLabel = CodexVm.InputLabel;
            CodexOutputLabel = CodexVm.OutputLabel;
            CodexCacheReadLabel = CodexVm.CacheReadLabel;

            // 토큰 4타일 표시 여부는 퍼센트가 아니라 실제 토큰 데이터 유무로 판단한다(Claude 와 동일 기준).
            var codexHasTokenData = CodexVm.LastSnapshot.HasData;
            _codexNoteMergedTotals = mergedTotals;
            CodexNote = WithSyncNote(Loc.ProviderCodexNote, mergedTotals);

            if (HasMergedDeviceTotals(mergedTotals))
            {
                CodexInputLabel = TokenOrDash(mergedTotals!.InputTokens);
                CodexOutputLabel = TokenOrDash(mergedTotals.OutputTokens);
                CodexCacheReadLabel = TokenOrDash(mergedTotals.CacheReadTokens);
                CodexDataSource = WithSyncNote(CodexDataSource, mergedTotals);
                codexHasTokenData = true;
            }
            _codexDataSourceMergedTotals = HasMergedDeviceTotals(mergedTotals) ? mergedTotals : null;
            _codexDataSourceText = CodexDataSource;

            _codexHasTokenData = codexHasTokenData;
            IsCodexUsageEmpty = !codexHasTokenData;
            IsCodexLoading = false;

            UpdateOverallStatus();
        });
    }

    private async Task RefreshOpenCodeInternalAsync()
    {
        await OpenCodeVm.RefreshAsync();

        var syncResult = TrySyncProviderSnapshot(UsageProviderKind.OpenCode, OpenCodeVm.LastSnapshot);
        var mergedTotals = syncResult.MergedTotals;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            // 다른 provider 와 같은 규칙: 신선한 값, 없으면 창이 유효한 최후 관측을 게이지에 쓴다.
            // 그마저 없으면(창이 리셋됨 등) 게이지는 비워 두고 마지막 관측 시각만 안내한다 —
            // Claude·Codex 는 이때 이 PC 의 마지막 성공값·로컬 로그가 남아 있지만 OpenCode 는
            // 공식 값을 다른 PC 에서만 받는 사용자가 많아, 로그인 버튼 대신 "갱신 대기" 를 보여 줘야 한다.
            if (!OpenCodeVm.HasWebQuota && CreateOpenCodeWebUsage(syncResult.Quota.Selected?.Quota) is { } syncedUsage)
                OpenCodeVm.ApplySyncedWebUsage(syncedUsage);

            ApplyOpenCodeSyncedQuotaNotice(syncResult.Quota.LastObserved);

            OpenCodeHasError = OpenCodeVm.HasError;
            OpenCodeErrorMessage = OpenCodeVm.ErrorMessage;
            OpenCodeSummary = OpenCodeVm.Summary;
            OpenCodeInputLabel = OpenCodeVm.InputLabel;
            OpenCodeOutputLabel = OpenCodeVm.OutputLabel;
            OpenCodeRequestCountLabel = OpenCodeVm.RequestCountLabel;
            OpenCodeCacheReadLabel = OpenCodeVm.CacheReadLabel;
            OpenCodeCacheWriteLabel = OpenCodeVm.CacheWriteLabel;
            OpenCodePercent = OpenCodeVm.Percent;
            IsOpenCodeUsageEmpty = OpenCodeVm.IsUsageEmpty;
            _lastOpenCodeRequestCount = OpenCodeVm.LastRequestCount;
            _lastOpenCodeInputTokens = OpenCodeVm.LastInputTokens;
            _lastOpenCodeOutputTokens = OpenCodeVm.LastOutputTokens;
            _openCodeHasPeriodUsage = OpenCodeVm.HasPeriodUsage;
            _openCodeNoteMergedTotals = mergedTotals;
            OpenCodeNote = WithSyncNote(OpenCodeVm.Note, mergedTotals);
            OpenCodePlanLabel = OpenCodeVm.PlanLabel;

            if (HasMergedDeviceTotals(mergedTotals))
            {
                OpenCodeRequestCountLabel = RequestCountOrDash(mergedTotals!.RequestCount);
                OpenCodeInputLabel = TokenOrDash(mergedTotals.InputTokens);
                OpenCodeOutputLabel = TokenOrDash(mergedTotals.OutputTokens);
                OpenCodeCacheReadLabel = TokenOrDash(mergedTotals.CacheReadTokens);
                OpenCodeCacheWriteLabel = TokenOrDash(mergedTotals.CacheWriteTokens);
                OpenCodeSummary = Loc.CurrentLang == "ko"
                    ? $"오늘 {mergedTotals.RequestCount}회 · 입력 {UsageCalculator.FormatTokenShort(mergedTotals.InputTokens)} · 출력 {UsageCalculator.FormatTokenShort(mergedTotals.OutputTokens)}"
                    : $"Today {mergedTotals.RequestCount} req · in {UsageCalculator.FormatTokenShort(mergedTotals.InputTokens)} · out {UsageCalculator.FormatTokenShort(mergedTotals.OutputTokens)}";
                IsOpenCodeUsageEmpty = false;
                _lastOpenCodeRequestCount = mergedTotals.RequestCount;
                _lastOpenCodeInputTokens = mergedTotals.InputTokens;
                _lastOpenCodeOutputTokens = mergedTotals.OutputTokens;
                OpenCodePercent = OpenCodeVm.HasWebQuota ? OpenCodeVm.Percent : 0;
            }

            UpdateOverallStatus();
        });
    }

    /// <summary>
    /// 공식 값을 못 그리는 상태에서, 다른 PC 가 오늘 관측한 이력이 있으면 그 시각을 안내한다.
    /// OpenCode 를 이 PC 에서 쓰지 않는 사용자에게 로그인 버튼을 들이밀지 않기 위한 구분이다.
    /// 관측 이력이 없거나(=처음 쓰는 계정) 이 PC 가 직접 읽어냈으면 안내를 지우고 종전 동작으로 돌아간다.
    /// </summary>
    private void ApplyOpenCodeSyncedQuotaNotice(UsageSyncSnapshot? lastObserved)
    {
        if (OpenCodeVm.HasWebQuota || lastObserved?.Quota is not { HasData: true } quota)
        {
            OpenCodeVm.ClearStaleSyncedQuotaNotice();
            return;
        }

        // 이 PC 가 남긴 관측을 근거로 "다른 PC 대기 중" 이라 안내하면 앞뒤가 안 맞는다.
        if (string.Equals(lastObserved.DeviceId, _usageSync.DeviceId, StringComparison.OrdinalIgnoreCase))
        {
            OpenCodeVm.ClearStaleSyncedQuotaNotice();
            return;
        }

        OpenCodeVm.ApplyStaleSyncedQuotaNotice(
            lastObserved.DeviceName,
            quota.ObservedAtUtc ?? lastObserved.ObservedAtUtc);
    }

    /// <summary>"오늘 N개 세션" 라벨 클릭 — 목록 펼침/접기.</summary>
    [RelayCommand]
    private void ToggleSessionList() => IsSessionListExpanded = !IsSessionListExpanded;

    /// <summary>
    /// 목록에 한 번에 보여줄 최대 줄 수. 나머지는 "+N개 더" 로 알리고, 그 줄의 툴팁에 잘린 세션을 한 줄씩 보인다(#145).
    /// 목록만 따로 스크롤시키지 않는다 — 팝업 전체가 스크롤되는 안에서 목록이 휠을 가로채면 팝업이 움직이지 않는다.
    /// </summary>
    internal const int MaxSessionListRows = 8;

    /// <summary>툴팁에 늘어놓을 잘린 세션 수 상한 — 하루 수십 개여도 툴팁이 화면을 넘지 않게. 넘으면 "…" 한 줄.</summary>
    internal const int MaxSessionListTooltipRows = 30;

    /// <summary>
    /// 세션 목록을 최근 활동 순으로 다시 만든다.
    /// <paramref name="displayCount"/> 는 다른 PC 몫이 합쳐진 수라 이 PC 세션 수보다 클 수 있고,
    /// 그 차이는 목록으로 보여줄 방법이 없으므로(트랜스크립트가 이 PC 에 없다) 안내 문구로 남긴다.
    /// </summary>
    private void ApplySessionList(IReadOnlyList<SessionInfo> sessions, int displayCount)
    {
        var nowUtc = DateTime.UtcNow;
        var ordered = sessions.OrderByDescending(s => s.LastActivityUtc).ToList();

        TodaySessions = ordered
            .Take(MaxSessionListRows)
            .Select(s => new SessionListItem(s, nowUtc, ShowSessionTitles))
            .ToList();

        SessionListHiddenCount = ordered.Count - TodaySessions.Count;
        SessionListMoreTooltip = BuildHiddenSessionsTooltip(ordered.Skip(MaxSessionListRows), nowUtc);
        SessionListRemoteCount = Math.Max(0, displayCount - ordered.Count);
    }

    /// <summary>잘린 세션을 최근 활동 순으로 한 줄씩(<see cref="SessionListItem.SummaryLine"/>). 없으면 null.</summary>
    internal static string? BuildHiddenSessionsTooltip(IEnumerable<SessionInfo> hidden, DateTime nowUtc)
    {
        var lines = hidden.Take(MaxSessionListTooltipRows + 1).Select(s => new SessionListItem(s, nowUtc).SummaryLine).ToList();
        if (lines.Count == 0) return null;
        if (lines.Count > MaxSessionListTooltipRows) lines[MaxSessionListTooltipRows] = "…";
        return string.Join('\n', lines);
    }

    // Manual triggers (optional, usually RefreshAsync is enough)
    [RelayCommand]
    public async Task RefreshCodexAsync() => await RefreshAsync();

    private void CheckThresholds(double newPercent, string resetLabel, string ntfyTopic, DateTimeOffset? endedWindowResetAt)
    {
        var settings = _settingsService.Load();

        // 같은 토픽을 쓰는 다른 계정의 알림과 키가 겹치지 않도록 계정을 함께 넘긴다(#175).
        var accountId = CurrentClaudeOrgUuid();

        // 1. 할당량 초기화 감지 (100% -> 100% 미만)
        if (NotifyOnQuotaReset && _prevShortPercent >= 1.0 && newPercent < 1.0)
        {
            _notifier.ShowQuotaResetAlert(ntfyTopic, accountId: accountId, endedWindowResetAt: endedWindowResetAt,
                pushAccount: ClaudePushAccount());
        }

        // 2. 기본 사용량 임계값 알림
        foreach (var t in settings.Thresholds.OrderBy(x => x))
        {
            double tf = t / 100.0;
            if (_prevShortPercent < tf && newPercent >= tf)
            {
                _notifier.ShowUsageAlert(t, Loc.AlertWindowFiveHour, resetLabel, ntfyTopic, "Claude", ThresholdToPriority(t),
                    windowResetAt: _rawClaudeShortResetAt, accountId: accountId, pushAccount: ClaudePushAccount());
            }
        }

        // 3. 추가 사용량 알림 (기본 사용량 100% 소진 후 모드인 경우)
        if (ExtraAlertsArmed && ExtraHasLimit)
        {
            foreach (var t in settings.Thresholds.OrderBy(x => x))
            {
                double tf = t / 100.0;
                // 이전 값과 현재 값 비교 (초기값 0에서 첫 알림이 가지 않도록)
                if (_prevExtraPercent < tf && ExtraUsagePercent >= tf)
                {
                    _notifier.ShowUsageAlert(t, Loc.AlertWindowExtra, "", ntfyTopic, "Claude", ThresholdToPriority(t),
                        windowId: "extra", accountId: accountId, pushAccount: ClaudePushAccount());
                }
            }
            _prevExtraPercent = ExtraUsagePercent;
        }
    }

    // 이 PC 가 마지막으로 읽은 extra_usage — 언어가 바뀔 때 문구를 다시 만드는 재료(#351).
    private ExtraUsage? _lastClaudeExtraUsage;

    private void SetClaudeExtraUsage(bool enabled, bool hasLimit = false, double usagePercent = 0, string creditsLabel = "")
    {
        ExtraUsageEnabled = enabled;
        ExtraHasLimit = enabled && hasLimit;
        // 꺼져 있어도 문구가 있으면(켠 적 있는 계정의 "금액 · 꺼진 이유", #351) 줄과 게이지를 보인다.
        // 알림(추가 사용 전용 모드)은 켜져 있을 때만 이 값을 보므로 꺼진 상태의 값이 알림을 만들지 않는다.
        var visible = enabled || !string.IsNullOrEmpty(creditsLabel);
        ExtraUsagePercent = visible ? usagePercent : 0;
        ExtraCreditsLabel = creditsLabel;

        ClaudeVm.ExtraUsageVisible = visible;
        ClaudeVm.ExtraUsageEnabled = ExtraUsageEnabled;
        ClaudeVm.ExtraHasLimit = ExtraHasLimit;
        ClaudeVm.ExtraUsagePercent = ExtraUsagePercent;
        ClaudeVm.ExtraCreditsLabel = ExtraCreditsLabel;
    }

    /// <summary>
    /// 추가 사용량 임계값 알림을 볼 것인가. 화면의 전용 모드(<see cref="IsExtraOnlyMode"/>)와 따로 둔다(#375) — 창이 끝나면 화면은
    /// 바로 내리지만, 끝난 창의 마지막 추가 사용량은 다음 성공 조회 때 한 번 더 견줘야 한다.
    /// </summary>
    internal bool ExtraAlertsArmed { get; private set; }

    private void SetClaudeExtraOnlyMode(bool enabled)
    {
        ExtraAlertsArmed = enabled;
        ShowClaudeExtraOnlyMode(enabled);
    }

    private void ShowClaudeExtraOnlyMode(bool enabled)
    {
        IsExtraOnlyMode = enabled;
        ClaudeVm.IsExtraOnlyMode = enabled;
    }

    private static int ThresholdToPriority(int threshold) =>
        UsageCalculator.ThresholdToPriority(threshold);

    private string FormatResetLabel(DateTimeOffset? resetAt, bool isEstimated = false) =>
        UsageCalculator.FormatResetLabel(resetAt, isEstimated, ShowAbsoluteResetTime, DateTimeOffset.Now);

    /// <summary>
    /// 10분 미만 남은 리셋 라벨을 1초마다 업데이트 (초 단위 카운트다운).
    /// API 요청 없이 화면 표시만 갱신한다.
    /// </summary>
    private void UpdateResetLabelsIfNeeded()
    {
        var now = DateTimeOffset.Now;

        if (_rawClaudeShortResetAt.HasValue && (_rawClaudeShortResetAt.Value - now).TotalMinutes < 10)
            ClaudeVm.ShortReset = FormatResetLabel(_rawClaudeShortResetAt);

        if (_rawClaudeLongResetAt.HasValue && (_rawClaudeLongResetAt.Value - now).TotalMinutes < 10)
            ClaudeVm.LongReset = FormatResetLabel(_rawClaudeLongResetAt);

        if (_rawCodexShortResetAt.HasValue && (_rawCodexShortResetAt.Value - now).TotalMinutes < 10)
            CodexReset = FormatResetLabel(_rawCodexShortResetAt, _rawCodexShortResetEstimated);

        if (_rawCodexLongResetAt.HasValue && (_rawCodexLongResetAt.Value - now).TotalMinutes < 10)
            CodexLongReset = FormatResetLabel(_rawCodexLongResetAt);

        // 시간 진행률은 리셋 시각만 있으면 매 순간 계산 가능 — 매초 갱신해 막대가 부드럽게 흐르게 한다.
        DropEndedClaudeWindows(now);
        RecomputeClaudeTimeProgress(now);
        ClaudeVm.UpdateModelLimitTimeProgress(now, ShowAbsoluteResetTime);
        ClaudeVm.UpdateConsoleCreditsTimeProgress(now);
        RecomputeCodexTimeProgress(now);
        UpdateCodexAdditionalTimeProgress(now);
        OpenCodeVm.UpdateTimeProgress(now);
        HmsVm.UpdateTimeProgress(now);
        AntigravityVm.UpdateTimeProgress(now);
    }

    private void UpdateCodexAdditionalRows(DateTimeOffset now)
    {
        // 리셋이 지난 창은 다음 조회를 기다리지 않고 바로 뺀다 — 남겨 두면 리셋 전 사용률이 그대로 보인다.
        if (CodexAdditionalLimits.Any(row => UsageCalculator.IsWindowEnded(row.ResetAt, now)))
        {
            ApplyCodexAdditionalLimits(_codexAdditionalSource);
            return;
        }

        foreach (var row in CodexAdditionalLimits)
            row.UpdateTimeProgress(now, ShowAbsoluteResetTime);
    }

    private void UpdateCodexAdditionalTimeProgress(DateTimeOffset now)
    {
        UpdateCodexAdditionalRows(now);
    }

    /// <summary>
    /// 리셋 시각이 지난 Claude 5시간·7일 창은 새 값을 받기 전까지 0% 로 내린다(#372, Codex <c>DropExpiredWindows</c> 와 같은 규칙).
    /// API 가 막혀(403 쿨다운 등) 이 실행에서 마지막으로 성공한 값을 그대로 두면, 끝난 창의 사용률이 지금 창처럼 보인다 —
    /// 디스크 캐시·동기화 최후 폴백·모델 한도 행은 이미 끝난 창을 거른다. 원본 리셋 시각과 <c>_prevShortPercent</c> 는
    /// 그대로 둔다: 다음 성공 때 초기화 알림이 끝난 창의 리셋 시각을 사건 식별자로 쓴다(#175).
    /// 매초 타이머에서도 불리므로 내린 뒤 트레이 아이콘 비율·상태 문구(<see cref="UpdateOverallStatus"/>)도 다시 만든다(PR #373 리뷰).
    /// </summary>
    internal void DropEndedClaudeWindows(DateTimeOffset now)
    {
        var dropped = false;
        if (UsageCalculator.IsWindowEnded(_rawClaudeShortResetAt, now) && _droppedClaudeShortResetAt != _rawClaudeShortResetAt)
        {
            _droppedClaudeShortResetAt = _rawClaudeShortResetAt;
            ClaudeVm.ShortPercent = 0;
            ClaudeVm.ShortReset = "";
            ClaudeVm.ShortSummary = Loc.UsageSummary(0);
            ClaudeVm.ShortDepletion = "";
            ShortUsagePercent = 0;
            ShortResetLabel = "";
            if (_lastKnownShortPercent.HasValue) _lastKnownShortPercent = 0;
            _lastKnownShortReset = "";
            // 기본 사용량이 0% 로 돌아왔으니 "추가 사용 소진" 표시도 내린다(#375). 알림 비교(ExtraAlertsArmed)는 그대로 둔다 —
            // 끄면 다음 성공 조회의 CheckThresholds 가 끝난 창의 마지막 조회에서 본 추가 사용량 임계값 돌파를 건너뛴다.
            ShowClaudeExtraOnlyMode(false);
            dropped = true;
        }

        if (UsageCalculator.IsWindowEnded(_rawClaudeLongResetAt, now) && _droppedClaudeLongResetAt != _rawClaudeLongResetAt)
        {
            _droppedClaudeLongResetAt = _rawClaudeLongResetAt;
            ClaudeVm.LongPercent = 0;
            ClaudeVm.LongReset = "";
            ClaudeVm.LongSummary = Loc.UsageSummary(0);
            ClaudeVm.LongDepletion = "";
            LongUsagePercent = 0;
            LongResetLabel = "";
            if (_lastKnownLongPercent.HasValue) _lastKnownLongPercent = 0;
            _lastKnownLongReset = "";
            dropped = true;
        }

        if (dropped) UpdateOverallStatus();
    }

    /// <summary>
    /// Claude 5시간/7일 윈도우의 "시간 진행률"을 리셋 시각으로부터 역산한다.
    /// 윈도우 시작 = 리셋 - 윈도우 길이(5h / 7d) 이므로, 경과 비율 = 1 - 남은시간/윈도우길이.
    /// UsageCapped = min(사용량, 시간) 은 보라 레이어 폭 — 사용량이 시간을 앞지른 만큼만 주황으로 노출된다.
    /// </summary>
    private void RecomputeClaudeTimeProgress(DateTimeOffset now)
    {
        // 소진 예측과 동일한 하한(5h→5분, 7d→2시간)으로 윈도우 초반에는 페이스 판정을 유보한다.
        // 리셋 직후 1~2분 사용이 "거의 전부 초과(주황)"로 과장돼 보이는 것을 막는다(settled=false → 초과색·문구 억제).
        var shortTime = UsageCalculator.TimeProgress(_rawClaudeShortResetAt, TimeSpan.FromHours(5), now);
        bool shortSettled = IsPaceSettled(shortTime, TimeSpan.FromHours(5), TimeSpan.FromMinutes(5));
        ClaudeVm.HasShortTimeline = shortTime.HasValue;
        ClaudeVm.ShortTimePercent = shortTime ?? 0;
        ClaudeVm.ShortUsageCapped = shortSettled ? Math.Min(ClaudeVm.ShortPercent, shortTime!.Value) : ClaudeVm.ShortPercent;
        ClaudeVm.ShortPaceTip     = Loc.PaceTip(shortTime, ClaudeVm.ShortPercent, shortSettled);

        var longTime = UsageCalculator.TimeProgress(_rawClaudeLongResetAt, TimeSpan.FromDays(7), now);
        bool longSettled = IsPaceSettled(longTime, TimeSpan.FromDays(7), TimeSpan.FromHours(2));
        ClaudeVm.HasLongTimeline = longTime.HasValue;
        ClaudeVm.LongTimePercent = longTime ?? 0;
        ClaudeVm.LongUsageCapped = longSettled ? Math.Min(ClaudeVm.LongPercent, longTime!.Value) : ClaudeVm.LongPercent;
        ClaudeVm.LongPaceTip     = Loc.PaceTip(longTime, ClaudeVm.LongPercent, longSettled);
    }

    /// <summary>
    /// Codex 시간선(시간 진행률 마커)을 실제 창 길이로 역산한다.
    /// Claude 와 달리 창 길이가 고정이 아니므로(5시간 · 주간 …) 응답의 window_minutes 를 써야 한다.
    /// 5시간으로 하드코딩하면 주간 창에서 진행률이 음수 → 0 으로 잘려 마커가 왼쪽 끝에 숨는다.
    /// </summary>
    private void RecomputeCodexTimeProgress(DateTimeOffset now)
    {
        var shortTime = UsageCalculator.TimeProgress(_rawCodexShortResetAt, _rawCodexShortWindow, now);
        HasCodexShortTimeline = shortTime.HasValue;
        CodexShortTimePercent = shortTime ?? 0;
        CodexShortPaceTip = Loc.PaceTip(shortTime, CodexPercent,
            IsPaceSettled(shortTime, _rawCodexShortWindow, _rawCodexShortWindow / 60));

        var longTime = UsageCalculator.TimeProgress(_rawCodexLongResetAt, _rawCodexLongWindow, now);
        HasCodexLongTimeline = longTime.HasValue;
        CodexLongTimePercent = longTime ?? 0;
        CodexLongPaceTip = Loc.PaceTip(longTime, CodexLongPercent,
            IsPaceSettled(longTime, _rawCodexLongWindow, _rawCodexLongWindow / 60));
    }

    // 페이스 판정 기준은 Antigravity 행(QuotaGaugeRow)도 같이 쓰므로 UsageCalculator 에 둔다.
    private static bool IsPaceSettled(double? timeProgress, TimeSpan window, TimeSpan minElapsed)
        => UsageCalculator.IsPaceSettled(timeProgress, window, minElapsed);

    /// <summary>
    /// ShowAbsoluteResetTime 토글 시 4개 reset 라벨을 raw 값에서 즉시 재포맷.
    /// (API 재호출 없이 사용자가 토글한 즉시 반영)
    /// Antigravity·OpenCode 는 각자 같은 이름의 프로퍼티를 갖고 있어 값만 그대로 밀어 넣으면
    /// 각 ViewModel 의 OnShowAbsoluteResetTimeChanged 가 자기 라벨을 알아서 재포맷한다.
    /// </summary>
    partial void OnShowAbsoluteResetTimeChanged(bool value)
    {
        ClaudeVm.ShortReset = FormatResetLabel(_rawClaudeShortResetAt);
        ClaudeVm.LongReset  = FormatResetLabel(_rawClaudeLongResetAt);
        CodexReset       = FormatResetLabel(_rawCodexShortResetAt, _rawCodexShortResetEstimated);
        CodexLongReset   = FormatResetLabel(_rawCodexLongResetAt);
        UpdateCodexAdditionalTimeProgress(DateTimeOffset.Now);
        AntigravityVm.ShowAbsoluteResetTime = value;
        OpenCodeVm.ShowAbsoluteResetTime    = value;
        HmsVm.ShowAbsoluteResetTime         = value;
    }

    /// <summary>
    /// Claude·GPT 한도 표시 토글 — API 재호출 없이 마지막 값으로 Antigravity 행과 트레이 대표값을 다시 만든다.
    /// 자동 모드 판정(<see cref="HasRecentAntigravityUsage"/>)도 이 행 목록을 보므로 함께 바뀐다.
    /// </summary>
    partial void OnShowAntigravityThirdPartyQuotaChanged(bool value)
    {
        AntigravityVm.ShowThirdPartyQuota = value;
        // 휴대폰도 다음 갱신을 기다리지 않고 바로 맞춘다(#304). 아직 조회 전이면 보낼 값이 없다.
        if (AntigravityVm.LastSnapshot.HasData) PublishAntigravityMobile();
        // 화면 쪽 AntigravityHasData 는 보이는 행이 없으면 꺼져 있을 수 있다 — 켜면 다시 보여야 하므로 원본 상태를 본다.
        if (!AntigravityVm.HasData) return;   // 시작 시 설정을 읽는 시점 등 — 아직 그릴 값이 없다

        AntigravityHasData = HasVisibleAntigravityQuota(AntigravityVm.HasData, AntigravityVm.Models.Count, AntigravityVm.HasError);
        AntigravityModels = AntigravityVm.Models;
        AntigravityPercent = AntigravityVm.Percent;
        UpdateOverallStatus();
    }

    /// <summary>
    /// 화면에 Antigravity 섹션을 그릴지 — 받은 값이 있고, 보여줄 행이나 보여줄 오류가 있을 때만.
    /// Claude·GPT 창을 숨긴 설정에서 응답에 그 창만 남으면(예: Gemini 창이 모두 disabled) 행이 하나도 없는데,
    /// 그대로 켜 두면 빈 섹션과 함께 트레이가 모르는 값을 "Antigravity 0%" 로 적는다.
    /// 오류가 있으면 켜 둔다 — 오류 문구도 이 섹션 안에 있다(<see cref="ShouldClearAntigravityFallbackData"/> 와 같은 이유).
    /// </summary>
    internal static bool HasVisibleAntigravityQuota(bool hasData, int visibleRows, bool hasError) =>
        hasData && (visibleRows > 0 || hasError);

    partial void OnWeatherEnabledChanged(bool value) => NotifyWeatherComputed();
    partial void OnWeatherLatitudeChanged(double? value) => NotifyWeatherComputed();
    partial void OnWeatherLongitudeChanged(double? value) => NotifyWeatherComputed();
    partial void OnWeatherLocationNameChanged(string value)
    {
        NotifyWeatherComputed();
        OnPropertyChanged(nameof(WeatherShortLocation));
    }
    partial void OnWeatherTooltipLabelChanged(string value) => OnPropertyChanged(nameof(WeatherPopupLabel));
    partial void OnWeatherTemperatureLabelChanged(string value) => OnPropertyChanged(nameof(WeatherHasCurrent));

    private void NotifyWeatherComputed()
    {
        OnPropertyChanged(nameof(WeatherHasLocation));
        OnPropertyChanged(nameof(WeatherHasCurrent));
        OnPropertyChanged(nameof(WeatherPopupLabel));
    }

    internal static string ParseFriendlyError(string raw)
    {
        var msgText = raw;
        try
        {
            var start = raw.IndexOf('{');
            if (start >= 0)
            {
                var json = raw[start..];
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out var err))
                {
                    if (err.TryGetProperty("message", out var msg))
                        msgText = msg.GetString() ?? raw;
                    // 특정 에러 타입을 감지하여 사용자 친화적 메시지로 전환
                    var errorType = err.TryGetProperty("type", out var t) ? t.GetString() : null;
                    if (errorType == "permission_error" || msgText?.Contains("does not support") == true)
                        return Loc.ApiPermissionDenied;
                }
            }
        }
        catch { }
        if (raw.Contains("429") || raw.Contains("rate_limit"))
            return Loc.RateLimited;
        var display = msgText ?? raw;
        return Loc.ApiError(display.Length > 200 ? display[..200] + "…" : display);
    }

    private static string CalcDepletionLabel(Models.UsageWindow w) =>
        UsageCalculator.CalcDepletionLabel(w, DateTimeOffset.Now);

    private static string CalcLongDepletionLabel(Models.UsageWindow w) =>
        UsageCalculator.CalcLongDepletionLabel(w, DateTimeOffset.Now);

    private static string CalcCostLabel(long input, long output, long cacheRead, long cacheWrite) =>
        UsageCalculator.CalcCostLabel(input, output, cacheRead, cacheWrite);

    public NotificationSettings GetCurrentSettings()
    {
        var settings = _settingsService.Load();
        settings.UsageSyncEnabled = UsageSyncEnabled;
        settings.UsageSyncFolderPath = UsageSyncFolderPath.Trim();
        settings.UsageSyncApiSnapshotTtlMinutes = Math.Max(1, UsageSyncApiSnapshotTtlMinutes);
        settings.UsageSyncLocalSnapshotTtlHours = Math.Max(1, UsageSyncLocalSnapshotTtlHours);
        settings.KeepPopupAboveTaskbar = KeepPopupAboveTaskbar;
        settings.UsagePanelOpacity = UsagePanelOpacity;
        return settings;
    }

    private async Task RefreshWeatherInternalAsync()
    {
        var interval = TimeSpan.FromMinutes(WeatherRefreshIntervalMinutes);
        if (DateTimeOffset.Now - _weatherLastRefresh < interval)
            return;

        WeatherVm.Enabled = WeatherEnabled;
        WeatherVm.ShowInTrayTooltip = WeatherShowInTrayTooltip;
        WeatherVm.LocationMode = WeatherLocationMode;
        WeatherVm.LocationName = WeatherLocationName;
        WeatherVm.CountryCode = WeatherCountryCode;
        WeatherVm.Latitude = WeatherLatitude;
        WeatherVm.Longitude = WeatherLongitude;
        WeatherVm.Timezone = WeatherTimezone;
        WeatherVm.RefreshIntervalMinutes = WeatherRefreshIntervalMinutes;
        WeatherVm.DailyForecastEnabled = WeatherDailyForecastEnabled;
        WeatherVm.DailyForecastTime = WeatherDailyForecastTime;
        WeatherVm.ConditionAlertsEnabled = WeatherConditionAlertsEnabled;
        WeatherVm.RainProbabilityThreshold = WeatherRainProbabilityThreshold;
        WeatherVm.HighTemperatureThresholdC = WeatherHighTemperatureThresholdC;
        WeatherVm.LowTemperatureThresholdC = WeatherLowTemperatureThresholdC;
        WeatherVm.WindSpeedThresholdKmh = WeatherWindSpeedThresholdKmh;
        WeatherVm.OfficialAlertsEnabled = WeatherOfficialAlertsEnabled;
        WeatherVm.ForecastSource = WeatherForecastSource;
        WeatherVm.ForecastModel = WeatherForecastModel;

        await WeatherVm.RefreshAsync();
        _weatherLastRefresh = DateTimeOffset.Now;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            WeatherStatusLabel = WeatherVm.StatusLabel;
            WeatherTooltipLabel = WeatherVm.TooltipLabel;
            WeatherHasError = WeatherVm.HasError;
            WeatherErrorMessage = WeatherVm.ErrorMessage;
            WeatherTemperatureLabel = WeatherVm.TemperatureLabel;
            WeatherConditionLabel = WeatherVm.ConditionLabel;
            WeatherIcon = WeatherVm.Icon;
        });
    }

    // BMP-only (U+2600–U+26FF, U+2744): WPF can render these via Segoe UI Symbol.
    // High-plane emoji (U+1F3xx) like 🌤🌫🌦🌧⛈ aren't covered by symbol fonts, so
    // we collapse those conditions onto the closest BMP analogue.
    private static string GetWeatherIcon(string conditionKey) => conditionKey switch
    {
        "clear" or "mainly_clear" => "☀",
        "partly_cloudy" => "⛅",
        "overcast" or "fog" => "☁",
        "drizzle" or "freezing_drizzle" => "☂",
        "rain" or "freezing_rain" or "rain_showers" => "☔",
        "snow" or "snow_grains" or "snow_showers" => "❄",
        "thunderstorm" => "⚡",
        _ => "•"
    };

    private static string GetWeatherConditionLabel(string conditionKey) => conditionKey switch
    {
        "clear" => Loc.WeatherClear,
        "mainly_clear" => Loc.WeatherMainlyClear,
        "partly_cloudy" => Loc.WeatherPartlyCloudy,
        "overcast" => Loc.WeatherOvercast,
        "fog" => Loc.WeatherFog,
        "drizzle" or "freezing_drizzle" => Loc.WeatherDrizzle,
        "rain" or "freezing_rain" or "rain_showers" => Loc.WeatherRain,
        "snow" or "snow_grains" or "snow_showers" => Loc.WeatherSnow,
        "thunderstorm" => Loc.WeatherThunderstorm,
        _ => Loc.WeatherUnknown
    };

    /// <summary>마지막 조회에서 Codex·OpenCode 하단 안내에 붙인 다른 PC 합산 정보. 언어가 바뀌면 이걸로 안내를 다시 만든다.</summary>
    private UsageSyncMergedLocalTotals? _codexNoteMergedTotals;
    private UsageSyncMergedLocalTotals? _openCodeNoteMergedTotals;

    /// <summary>
    /// Codex·OpenCode 하단 안내를 지금 언어로 다시 만든다(#310). 안내는 조회 때만 만들어져, 언어를 바꿔도 다음 새로고침
    /// 전까지 옛 언어로 남았다. <see cref="OpenCodeViewModel.RefreshLocalizedLabels"/> 뒤에 불러야 한다.
    /// </summary>
    internal void RefreshProviderNotes()
    {
        CodexNote = WithSyncNote(Loc.ProviderCodexNote, _codexNoteMergedTotals);
        OpenCodeNote = WithSyncNote(OpenCodeVm.Note, _openCodeNoteMergedTotals);
    }

    private void OnLanguageChanged()
    {
        // 종료 중이면 Application.Current 가 이미 null 이다 — 갱신할 화면도 없으므로 그냥 넘어간다.
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            ClaudeVm.RefreshLocalizedLabels();
            OpenCodeVm.RefreshLocalizedLabels();
            RefreshProviderNotes();
            HmsVm.RefreshLanguage();
            AntigravityVm.RefreshLocalizedLabels();
            // 행 객체가 새로 만들어지므로 미러 프로퍼티도 다시 가리켜야 화면이 바뀐다.
            AntigravityModels = AntigravityVm.Models;
            AntigravityAiCreditsNotice = AntigravityVm.AiCreditsNotice;
            ApplyCodexAdditionalLimits(_codexAdditionalSource);
            CodexVm.RefreshCreditsLabel();
            // 이 PC 가 읽은 추가 사용 문구("크레딧 없음" 등, #351)도 다음 조회를 기다리지 않고 다시 만든다.
            if (_lastClaudeExtraUsage is { } lastExtra && ClaudeVm.ExtraUsageVisible)
            {
                ExtraCreditsLabel = ClaudeExtraUsageText.Describe(lastExtra);
                ClaudeVm.ExtraCreditsLabel = ExtraCreditsLabel;
            }
            ClaudeVm.RebuildModelLimits(DateTimeOffset.Now, ShowAbsoluteResetTime);
            // 안내·출처 문구는 값이 필드에 담겨 있어 다시 만들어야 바뀐다(다음 조회까지 기다리지 않도록).
            AntigravityNote = Loc.ProviderAntigravityNote;
            RefreshAntigravityDataSourceLabel();
            RefreshSyncOriginLabels();
            OnPropertyChanged(string.Empty);
        });
    }

    public void Dispose()
    {
        Loc.LanguageChanged -= OnLanguageChanged;
        _credentials.CredentialsChanged -= OnCredentialsChanged;
        _credentials.Dispose();
        _antigravity.Dispose();
        _timer.Dispose();
        _countdownTimer.Dispose();
        _updateTimer.Dispose();
        _idleUpdateTimer.Dispose();
        Mobile.Dispose();
        CancelClaudeLoginWatch();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Antigravity 최후 폴백 적용 후 HasData 를 다시 꺼야 하는지 — 보여줄 모델도 없고 로컬에
    /// 진짜 에러도 없을 때만 그렇다. 에러가 있으면 HasData 를 켜 둬야 한다 — UsagePopup 의
    /// Antigravity 섹션은 AntigravityHasData 하나로만 렌더 여부가 갈리고 에러 텍스트도 그
    /// 섹션 안에 중첩돼 있어(줄 1340/1404-1405), 여기서 꺼버리면 모델뿐 아니라 에러 메시지까지
    /// 함께 가려진다(2026-09-15 PR #162 리뷰에서 실제로 이 순서로 회귀했다: 모델 0개 → HasData
    /// 무조건 false → 되살려 둔 HasError 텍스트도 같이 숨음).
    /// </summary>
    internal static bool ShouldClearAntigravityFallbackData(bool usedFallbackModels, bool hadGenuineLocalError) =>
        !usedFallbackModels && !hadGenuineLocalError;

    private async Task RefreshAntigravityInternalAsync()
    {
        AntigravityVm.IsEnabled = IsAntigravityEnabled;
        await AntigravityVm.RefreshAsync();

        // Codex/OpenCode 와 동일하게 무조건 동기화한다 — IsAntigravityEnabled 는 표시 여부
        // 설정일 뿐 이 provider 를 이 PC 에서 실제로 쓰는지와 무관하다. 여기서 조건부로 걸면
        // "이 PC 는 Antigravity 를 안 쓴다" 상황에서 정작 필요한 동기화 읽기까지 막혀버린다.
        // 표시를 끈 PC 는 로컬 조회를 건너뛰므로 할당량 없는 스냅샷만 쓰게 되고(다른 PC 에 영향 없음),
        // 다른 PC 값으로 섹션을 다시 켜지 않도록 아래 적용 단계에서만 막는다.
        var antigravityQuotaCandidates = TrySyncAntigravityQuota();

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            AntigravityNote = Loc.ProviderAntigravityNote;
            _antigravityQuotaOrigin = null;

            // 이 PC 에서 Antigravity 에 로그인하지 않았거나 조회가 실패하면 다른 PC 가 올린 값으로 채운다.
            // 할당량은 구글 계정 단위라 어느 PC 에서 받아도 같은 값이다. 신선도 기준을 넘겼어도 24시간
            // 이내 관측치 중 아직 리셋되지 않은 모델이 남아 있으면 최후 폴백으로 쓴다(Codex 와 같은 이유).
            // 화면에 항상 관측 기기·시각을 함께 표시하므로 오래된 값이라는 사실이 가려지지는 않는다.
            if (IsAntigravityEnabled &&
                !AntigravityVm.HasData &&
                antigravityQuotaCandidates.Selected is { Quota.HasData: true } snapshot)
            {
                // ApplyQuota 는 자기 안에서 HasError 를 무조건 false 로 지운다 — 이 PC 의 로컬 조회가
                // 로그인 필요 등 진짜 에러(정보성 아님)로 실패한 경우라면 그 상태를 보존해 뒀다가
                // 되살린다. 최후 폴백 창이 24시간까지 넓어지면서 이 상태를 최대 하루 가까이 가릴
                // 위험도 커졌다 — Codex 쪽과 같은 이유(RefreshCodexInternalAsync 참고).
                var hadGenuineLocalError = AntigravityVm.HasError;
                var localErrorMessage = AntigravityVm.ErrorMessage;

                AntigravityVm.ApplyQuota(
                    ToAntigravityModelQuotas(snapshot.Quota!.Models),
                    snapshot.Quota.TierName,
                    snapshot.Quota.PaidTierName,
                    snapshot.Quota.AiCredits,
                    snapshot.Quota.AiCreditsMinimum);

                // 스냅샷에 담긴 모델이 전부 리셋을 지나 ApplyQuota 의 필터에서 다 걸러졌을 수 있다
                // (Models.Count == 0). ApplyQuota 는 빈 목록에도 HasData 를 무조건 true 로
                // 남기므로, 보여줄 모델도 없고 로컬 에러도 없다면 폴백 자체가 없었던 것과 같은
                // 상태로 되돌린다 — 안 그러면 빈 섹션·0% 게이지만 뜬다.
                var usedFallbackModels = AntigravityVm.Models.Count > 0;
                if (ShouldClearAntigravityFallbackData(usedFallbackModels, hadGenuineLocalError))
                {
                    AntigravityVm.HasData = false;
                }

                // 모델을 하나도 못 쓴 폴백이면 아래에서 출처도 밝히지 않는다. 그 스냅샷의 크레딧만 남기면
                // 최대 24시간 전 잔액이 지금 값처럼 보이므로(로컬 에러 때문에 섹션이 켜진 경우) 함께 버린다.
                if (!usedFallbackModels)
                {
                    AntigravityVm.AiCreditsText = "";
                    AntigravityVm.AiCreditsNotice = "";
                }

                if (hadGenuineLocalError)
                {
                    AntigravityVm.HasError = true;
                    AntigravityVm.ErrorMessage = localErrorMessage;
                }

                // 다른 PC 의 값을 보고 있다는 것은 Codex 와 같은 자리(오른쪽 출처)에 적는다.
                // 실제로 보여줄 모델이 있을 때만 남긴다 — 모델이 없으면(위에서 에러만 살린
                // 경우 포함) 그 기기의 값을 쓰고 있는 게 아니므로 출처를 밝힐 이유가 없다.
                if (usedFallbackModels)
                {
                    _antigravityQuotaOrigin = (
                        snapshot.DeviceName,
                        snapshot.Quota.ObservedAtUtc ?? snapshot.ObservedAtUtc);
                }
            }
            RefreshAntigravityDataSourceLabel();

            AntigravityHasData = HasVisibleAntigravityQuota(AntigravityVm.HasData, AntigravityVm.Models.Count, AntigravityVm.HasError);
            AntigravityHasError = AntigravityVm.HasError;
            AntigravityErrorMessage = AntigravityVm.ErrorMessage;
            AntigravityTierName = AntigravityVm.TierName;
            AntigravityPaidTierName = AntigravityVm.PaidTierName;
            AntigravityAiCreditsText = AntigravityVm.AiCreditsText;
            AntigravityAiCreditsNotice = AntigravityVm.AiCreditsNotice;
            AntigravityModels = AntigravityVm.Models;
            AntigravityPercent = AntigravityVm.Percent;
        });
    }

    /// <summary>
    /// Antigravity 할당량을 공유 폴더에 쓰고 다른 PC 것을 읽어 온다.
    /// 토큰 합계 개념이 없는 provider 라 <see cref="TrySyncProviderSnapshot"/> 대신 할당량만 주고받는다.
    ///
    /// 계정 키는 두지 않는다(Codex 등 다른 provider 와 동일). 이 기능이 쓰이는 상황이 바로
    /// "이 PC 는 Antigravity 에 로그인하지 않았다" 인데, 그러면 이메일을 몰라 계정 해시가 달라지고
    /// 정작 필요한 PC 가 상대 폴더를 못 읽는다. 공유 폴더 자체가 한 사용자 것이라는 전제로 묶는다.
    ///
    /// 할당량 후보는 다른 provider 와 같은 <see cref="UsageSyncService.SelectQuotaCandidates"/> 로 고른다.
    /// </summary>
    private UsageSyncQuotaCandidates TrySyncAntigravityQuota()
    {
        PublishAntigravityMobile();
        if (!IsAnySyncActive)
            return UsageSyncQuotaCandidates.None;

        try
        {
            var local = AntigravityVm.LastSnapshot;
            // 휴대폰 피드와 같은 계정 키(로그인한 Google 계정 이메일, #362)의 해시를 싣고, 다른 계정 PC 의 값은 거른다(#363).
            // 폴더는 계속 계정 없이 묶는다 — 로그인하지 않은 PC 가 읽을 수 있어야 하고, 예전 PC 와도 같은 폴더를 쓴다.
            var accountIdHash = UsageSyncService.BuildAccountIdHash(
                UsageProviderKind.Antigravity, AntigravityMobileAccountKey(local));
            var snapshot = _usageSync.CreateSnapshot(
                UsageProviderKind.Antigravity,
                null,
                CreateAntigravityQuotaSnapshot(local),
                new UsageSyncLocalTotals(),
                local.HasData ? "" : ClassifyProviderError(local.ErrorMessage));
            snapshot.AccountIdHash = accountIdHash;
            var today = DateOnly.FromDateTime(DateTime.Now);
            var (_, quotaPool) = GatherSyncSnapshots(snapshot, UsageProviderKind.Antigravity, null, today, fallbackToAnyAccount: false);
            MarkUsageSyncSucceeded(UsageProviderKind.Antigravity);
            return _usageSync.SelectQuotaCandidates(
                SyncFolderOrEmpty, UsageProviderKind.Antigravity, null, today, quotaPool, UsageSyncApiTtl, accountIdHash);
        }
        catch (Exception ex)
        {
            MarkUsageSyncFailed(UsageProviderKind.Antigravity, ex);
            return UsageSyncQuotaCandidates.None;
        }
    }

    /// <summary>
    /// 이 PC 의 Antigravity 값을 휴대폰 피드에 넣는다. 공유 폴더·PC 직접 동기화와 달리 팝업과 같은 표시 규칙으로
    /// 거른 값을 보낸다(#304) — 휴대폰은 받은 창을 모두 그리므로, 원본을 보내면 숨긴 Claude·GPT 창이 휴대폰에만 보인다.
    /// 다른 PC 로는 원본을 그대로 보낸다: 받는 PC 가 자기 설정으로 거른다.
    /// </summary>
    private void PublishAntigravityMobile()
    {
        if (!IsMobileProviderVisible(UsageProviderKind.Antigravity)) return;
        var mobileLocal = AntigravityVm.LastSnapshot;
        var showThirdParty = ShowAntigravityThirdPartyQuota;
        PublishMobile(UsageProviderKind.Antigravity, AntigravityMobileAccountKey(mobileLocal), "",
            () => CreateAntigravityMobileQuotaSnapshot(mobileLocal, showThirdParty), null,
            mobileLocal.HasData ? "" : ClassifyProviderError(mobileLocal.ErrorMessage));
    }

    /// <summary>
    /// Antigravity 의 휴대폰용 계정 키 — 로그인한 Google 계정 이메일을 소문자로 맞춘 것. 같은 계정을 쓰는 PC 들이
    /// 휴대폰에서 한 카드로 합쳐진다. 이메일을 모르면 null 이라 예전처럼 PC별 카드로 남는다(다른 계정을 합치지 않게).
    /// 원문은 휴대폰으로 가지 않는다: 피드가 <see cref="MobileAccountHash"/> 로 해시해 보낸다.
    /// </summary>
    internal static string? AntigravityMobileAccountKey(AntigravitySnapshot snapshot)
    {
        var email = snapshot.UserEmail?.Trim();
        return string.IsNullOrEmpty(email) ? null : email.ToLowerInvariant();
    }

    /// <summary>
    /// 휴대폰에 보낼 Antigravity 할당량 — <see cref="CreateAntigravityQuotaSnapshot"/> 에서 팝업에 보이지 않는 창을 뺀 것.
    /// 팝업과 같은 창 순서(공유 풀 우선, 짧은 창 먼저)로 정렬해 보낸다.
    /// 남는 창이 없어도 HasData 는 그대로 둔다: 쿼터 없이 보내면 피드가 직전 쿼터(숨기기 전의 Claude·GPT 창)를 이어 붙인다.
    /// </summary>
    internal static UsageSyncQuotaSnapshot? CreateAntigravityMobileQuotaSnapshot(AntigravitySnapshot snapshot, bool showThirdParty)
    {
        var quota = CreateAntigravityQuotaSnapshot(snapshot);
        if (quota is null) return null;
        var displayed = snapshot.Models.Where(m => AntigravityViewModel.IsDisplayedBucket(m.ModelId, showThirdParty));
        var ordered = AntigravityViewModel.SortBuckets(displayed, snapshot.Models);
        quota.Models = [.. ordered.Select(ToSyncModelQuota)];
        return quota;
    }

    /// <summary>
    /// 출처 문구를 현재 언어로 만든다. 다른 PC 값을 보고 있지 않으면 빈 문자열 —
    /// 로컬 조회 결과에는 "어디서 왔는지" 적을 것이 없다.
    /// </summary>
    private void RefreshAntigravityDataSourceLabel() =>
        AntigravityDataSource = _antigravityQuotaOrigin is { } origin
            ? Loc.UsageSyncQuotaFromDevice(origin.Device, UsageCalculator.FormatObservedAt(origin.ObservedAt, DateTimeOffset.Now))
            : "";

    internal static UsageSyncQuotaSnapshot? CreateAntigravityQuotaSnapshot(AntigravitySnapshot snapshot)
    {
        if (!snapshot.HasData || snapshot.Models.Count == 0)
            return null;

        return new UsageSyncQuotaSnapshot
        {
            HasData = true,
            TierName = snapshot.TierName ?? "",
            PaidTierName = snapshot.PaidTierName ?? "",
            AiCredits = snapshot.AiCredits,
            AiCreditsMinimum = snapshot.AiCreditsMinimum,
            Models = [.. snapshot.Models.Select(ToSyncModelQuota)],
        };
    }

    private static UsageSyncModelQuota ToSyncModelQuota(AntigravityModelQuota model) => new()
    {
        ModelId = model.ModelId,
        RemainingFraction = model.RemainingFraction,
        ResetAt = model.ResetTime,
        DisplayName = model.DisplayName,
        Window = model.TokenType,
        GroupName = model.GroupName,
        GroupDescription = model.GroupDescription,
        WindowMinutes = AntigravityViewModel.ResolveWindowLength(model) is { } length ? (int)length.TotalMinutes : null,
    };

    internal static IReadOnlyList<AntigravityModelQuota> ToAntigravityModelQuotas(UsageSyncModelQuota[] models) =>
        [.. models.Select(model => new AntigravityModelQuota
        {
            ModelId = model.ModelId,
            RemainingFraction = model.RemainingFraction,
            ResetTime = model.ResetAt,
            DisplayName = model.DisplayName,
            TokenType = model.Window,
            GroupName = model.GroupName,
            GroupDescription = model.GroupDescription,
        })];
}
