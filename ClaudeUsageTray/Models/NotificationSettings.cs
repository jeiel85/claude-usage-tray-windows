using System.Text.Json.Serialization;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.Forecasts;

namespace ClaudeUsageTray.Models;

public class NotificationSettings
{
    public string SelectedProvider { get; set; } = UsageProviderKind.Claude;

    public bool Enabled { get; set; } = true;

    // 5시간 윈도우 임계값 (%)
    public bool Threshold50 { get; set; } = true;
    public bool Threshold75 { get; set; } = true;
    public bool Threshold90 { get; set; } = true;
    public bool Threshold100 { get; set; } = true;

    // 레이트 리밋 알림
    public bool NotifyRateLimit { get; set; } = true;

    // 할당량 리셋 알림 (100% 소진 후 리셋 시)
    public bool NotifyOnQuotaReset { get; set; } = true;

    // ntfy.sh 토픽 (비어있으면 비활성)
    public string NtfyTopic { get; set; } = "";

    // 윈도우 시작 시 자동 실행
    public bool StartWithWindows { get; set; } = false;

    // 폴링 간격 (분)
    public int PollingIntervalMinutes { get; set; } = 2;

    // 이 PC에서 ntfy 발송 여부 (여러 PC 중복 방지용)
    public bool NtfySendFromThisPc { get; set; } = true;

    // 표시 언어 ("system"=OS 따라가기, "ko", "en", "zh", "ja")
    public string Language { get; set; } = "system";

    // 트레이 아이콘 표시 기준 (auto, claude, codex, opencode, antigravity)
    public string TrayDisplayMode { get; set; } = "auto";

    // 데이터가 없는 공급자 자동 숨김
    public bool HideInactiveProviders { get; set; } = true;

    // 명시적으로 표시할 공급자 목록 (기본값: 전체)
    public List<string> VisibleProviders { get; set; } = [
        UsageProviderKind.Claude,
        UsageProviderKind.Codex,
        UsageProviderKind.OpenCode,
        UsageProviderKind.Antigravity
    ];

    // 현재 popup에서 펼쳐 보여주는(=focused) 공급자.
    // 빈 문자열이면 MainViewModel이 자동 결정 (Claude 우선, 비활성 시 활성된 첫 공급자).
    // 사용자가 popup의 다른 공급자 행을 클릭하면 해당 키로 갱신되어 영속화된다.
    public string FocusedProvider { get; set; } = "";

    public const int CurrentProviderSettingsVersion = 1;

    /// <summary>
    /// 공급자 설정 형식 버전. 0 은 #183 이전 파일 — Gemini CLI 항목이 있고 Antigravity 표시 여부는 저장되지 않던 형식이다.
    /// 이 값이 없는 예전 파일도 0 으로 읽혀야 하므로 기본값은 0 으로 두고, 저장할 때 현재 버전을 채운다.
    /// </summary>
    public int ProviderSettingsVersion { get; set; }

    /// <summary>
    /// #183 이전 설정을 지금 형식으로 옮긴다. 이미 옮긴 설정에는 아무것도 하지 않는다.
    /// Antigravity 는 예전에 표시 설정이 없어 늘 보였으므로 표시 목록에 넣어 그 상태를 잇는다 —
    /// Gemini CLI 체크 상태를 물려받게 하면 Gemini CLI 만 꺼 두었던 사용자에게서 Antigravity 가 사라진다.
    /// Gemini CLI 로 고정해 둔 트레이 기준·펼친 공급자는 후속 제품인 Antigravity 로 잇는다.
    /// </summary>
    public void MigrateLegacyProviders()
    {
        if (ProviderSettingsVersion >= CurrentProviderSettingsVersion) return;

        VisibleProviders = [.. (VisibleProviders ?? []).Where(p => p != UsageProviderKind.LegacyGeminiCli).Distinct()];
        if (!VisibleProviders.Contains(UsageProviderKind.Antigravity))
            VisibleProviders.Add(UsageProviderKind.Antigravity);

        if (TrayDisplayMode == UsageProviderKind.LegacyGeminiCli)
            TrayDisplayMode = UsageProviderKind.Antigravity;
        if (FocusedProvider == UsageProviderKind.LegacyGeminiCli)
            FocusedProvider = UsageProviderKind.Antigravity;

        ProviderSettingsVersion = CurrentProviderSettingsVersion;
    }

    // v1.27.0 표시 옵션 토글
    // 구독 등급 배지 ("Claude Max 5x", "ChatGPT Plus" 등) 표시 여부 — v1.41.0 부터 전 공급자 공통
    public bool ShowPlanBadge { get; set; } = true;

    /// <summary>
    /// v1.40.x 까지 쓰던 Codex 전용 키. 그 시절 파일의 끄기 상태를 읽기만 하고 더는 쓰지 않는다(#149, v1.78.0) —
    /// 쓰기 호환은 v1.40.x 로 되돌아갈 때만 쓸모가 있었는데, 업데이트는 더 새 버전만 설치하고 v1.41.0 부터 모든 저장이
    /// <see cref="ShowPlanBadge"/> 를 함께 썼다. 읽기 쪽은 v1.40.x 에서 바로 올라오는 파일을 위해 남긴다(값이 늘 null 이라
    /// 저장하면 키가 사라진다). v1.41.0 이후 파일은 두 키가 같은 값이라 어느 순서로 읽혀도 결과가 같다.
    /// </summary>
    [JsonPropertyName("ShowCodexPlanBadge")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? LegacyShowCodexPlanBadge
    {
        get => null;
        set { if (value is { } legacy) ShowPlanBadge = legacy; }
    }

    /// <summary>
    /// Claude 등급 배지 줄 뒤에 계정 이름·조직("· 김민준 · Acme Corp")을 붙일지(#218). 기본 켜짐 —
    /// 스크린샷을 공유할 때 실명·회사명을 가리려면 끈다. 키가 없던 예전 파일도 켜짐으로 읽힌다.
    /// </summary>
    public bool ShowClaudeAccount { get; set; } = true;

    /// <summary>
    /// 팝업 세션 목록 툴팁에 세션 제목(첫 프롬프트)을 보일지(#145). 기본 켜짐 — 화면 공유·스크린샷 때 프롬프트를 가리려면 끈다.
    /// 키가 없던 예전 파일도 켜짐으로 읽힌다.
    /// </summary>
    public bool ShowSessionTitles { get; set; } = true;

    // 리셋 라벨에 절대 시각을 병기할지 ("1h 23m 후 리셋 (18:30)")
    public bool ShowAbsoluteResetTime { get; set; } = false;

    /// <summary>
    /// Antigravity 의 Claude·GPT(3p) 한도 창도 보여줄지. 기본은 꺼짐 — Gemini 한도만 보여준다.
    /// 이 키가 없던 예전 파일도 꺼짐으로 읽히므로 따로 옮길 것이 없다(<see cref="ProviderSettingsVersion"/> 를 올리지 않는다).
    /// </summary>
    public bool ShowAntigravityThirdPartyQuota { get; set; } = false;

    // 크레딧 줄마다 팝업에 보일지(#354). 기본 켜짐 — 키가 없던 예전 파일도 켜짐으로 읽힌다.
    // 추가 사용 전용 모드에서는 Claude 추가 크레딧 줄이 주 게이지라 끄지 않는다.
    public bool ShowClaudeExtraCredits { get; set; } = true;
    public bool ShowConsoleCredits { get; set; } = true;
    public bool ShowCodexCredits { get; set; } = true;
    public bool ShowAntigravityCredits { get; set; } = true;

    public bool KeepPopupAboveTaskbar { get; set; } = false;
    public double UsagePanelOpacity { get; set; } = 0.94;

    public bool UsageSyncEnabled { get; set; } = false;
    public string UsageSyncFolderPath { get; set; } = "";
    public int UsageSyncApiSnapshotTtlMinutes { get; set; } = 5;
    public int UsageSyncLocalSnapshotTtlHours { get; set; } = 24;

    /// <summary>
    /// 다른 기기에 보여 줄 이 PC 의 이름(#271). 비어 있으면 Windows 컴퓨터 이름 — 키가 없던 예전 파일도 그렇게 읽힌다.
    /// 휴대폰·다른 PC·공유 폴더 스냅샷·ntfy 알림이 모두 이 이름을 쓴다(<see cref="Services.PcName"/>).
    /// </summary>
    public string PcAlias { get; set; } = "";

    /// <summary>
    /// Claude 계정 별명(#307). 키는 휴대폰 계정 카드와 같은 Claude 계정 키(<c>orgUuid|accountUuid</c>) — 계정마다 따로 붙어,
    /// 계정을 바꾸면 그 계정의 별명이 쓰인다. 있으면 PC 팝업 배지·휴대폰 계정 카드·앱 푸시의 계정 이름 대신 쓰고,
    /// 앱 푸시 제목 앞에 "[별명]" 으로 붙인다(<see cref="Services.AccountAlias"/>). 키가 없던 예전 파일은 빈 사전.
    /// </summary>
    public Dictionary<string, string> ClaudeAccountAliases { get; set; } = new();

    /// <summary>
    /// 별명을 바꾼 시각(UTC, #313). 키는 <see cref="ClaudeAccountAliases"/> 와 같고, 지운 별명도 시각이 남는다 —
    /// PC 간 동기화에서 더 최근에 바꾼 쪽을 따르는 기준이다. 키가 없던 v1.70.0 파일은 빈 사전(가장 옛 시각으로 친다).
    /// </summary>
    public Dictionary<string, DateTimeOffset> ClaudeAccountAliasUpdatedAt { get; set; } = new();

    // 휴대폰 앱 연동(#220). 기본은 꺼짐 — 켜야 이 PC 가 휴대폰용 포트를 연다.
    public bool MobileEnabled { get; set; } = false;
    /// <summary>같은 Wi-Fi·유선 LAN 경로(TLS 핀 고정).</summary>
    public bool MobileLan { get; set; } = true;
    /// <summary>Tailscale 경로(100.64.0.0/10). Tailscale 이 없으면 바인딩할 주소가 없어 저절로 빠진다.</summary>
    public bool MobileTailscale { get; set; } = true;
    /// <summary>수신 포트. 설정 창에는 없고 파일에서만 바꾼다(다른 프로그램과 겹칠 때).</summary>
    public int MobilePort { get; set; } = Services.Mobile.MobileProtocol.DefaultPort;
    /// <summary>127.0.0.1 에도 연다 — 개발·에뮬레이터(adb reverse) 전용, 파일에서만 켠다.</summary>
    public bool MobileBindLoopback { get; set; } = false;

    /// <summary>
    /// Cloudflare Tunnel 경로(#225)가 쓰던 키. #379 에서 경로를 없앴다 — 이 버전은 모르는 키라 <see cref="UnknownFields"/> 에 담긴다.
    /// </summary>
    internal static readonly string[] RemovedCloudflareKeys =
        ["MobileCloudflare", "MobileCloudflareHostname", "MobileCloudflareTokenProtected", "MobileCloudflaredPath"];

    /// <summary>
    /// Input : 없음(읽은 설정)
    /// Output: 지운 키가 있었는가 — 없앤 Cloudflare 설정을 지운다
    /// 핵심 로직: 모르는 키는 저장할 때 그대로 다시 쓰므로(#89), 지우지 않으면 쓰지 않는 터널 토큰(DPAPI)이 파일에 계속 남는다.
    ///           LAN·Tailscale 을 끄고 Cloudflare 로만 열어 둔 PC 는 그대로 두면 휴대폰 연결이 말없이 꺼진다 — 밖에서 닿는
    ///           남은 경로인 Tailscale 을 켠다(인터넷에 열던 것보다 좁은 범위라 사용자가 연 범위를 넓히지 않는다).
    ///           <see cref="MigrateLegacyProviders"/> 처럼 읽을 때마다 같은 결과를 낸다. 파일에서는 SettingsService 가 바로 지운다(#381).
    /// </summary>
    public bool MigrateRemovedCloudflare()
    {
        if (UnknownFields is not { Count: > 0 } fields) return false;
        var tunnelOn = fields.TryGetValue("MobileCloudflare", out var on) && on.ValueKind == System.Text.Json.JsonValueKind.True;
        var removed = false;
        foreach (var key in RemovedCloudflareKeys) removed |= fields.Remove(key);
        if (fields.Count == 0) UnknownFields = null;
        if (tunnelOn && MobileEnabled && !MobileLan && !MobileTailscale && !MobileBindLoopback)
            MobileTailscale = true;
        return removed;
    }

    /// <summary>
    /// 100milionseek(DeepSeek 무료 API) 키(#306). DPAPI(현재 사용자) base64 로만 저장한다.
    /// 비어 있으면 일일 한도를 조회하지 않는다.
    /// </summary>
    public string HmsApiKeyProtected { get; set; } = "";

    // Backward compatibility with old schema used by ViewModel.
    [JsonIgnore]
    public bool NotifyOnRateLimit
    {
        get => NotifyRateLimit;
        set => NotifyRateLimit = value;
    }

    [JsonIgnore]
    public List<int> Thresholds
    {
        get
        {
            var list = new List<int>();
            if (Threshold50) list.Add(50);
            if (Threshold75) list.Add(75);
            if (Threshold90) list.Add(90);
            if (Threshold100) list.Add(100);
            return list;
        }
        set
        {
            var set = value ?? [];
            Threshold50 = set.Contains(50);
            Threshold75 = set.Contains(75);
            Threshold90 = set.Contains(90);
            Threshold100 = set.Contains(100);
        }
    }

    public string SkippedVersion { get; set; } = "";

    // 새 버전을 카운트다운 후 자동으로 설치할지. 끄면 업데이트 창은 그대로 뜨되 직접 실행해야 한다.
    public bool AutoUpdateEnabled { get; set; } = true;

    // 자동 설치까지의 대기 시간(초). 0 이하이면 기본값을 쓰고, 허용 범위를 벗어나면 잘라낸다.
    public int AutoUpdateCountdownSeconds { get; set; } = 60;

    // 카운트다운 만료로 "자동" 적용을 시도한 버전. 재시작 후에도 이 버전이 여전히 최신으로 남아 있으면
    // 적용이 실패한 것이므로 자동 재시도를 멈추고 수동 실행을 요구한다(다운로드-재시작 루프 방지).
    // 적용이 반영되면(현재 버전 >= 기록 버전) 시작 시 자동으로 비워진다.
    public string AutoUpdateAttemptedVersion { get; set; } = "";

    // 방화벽 규칙이 옛 위치를 가리키는지 확인을 마친 설치 exe 경로(#390) — 같은 위치에서는 다시 알리지 않는다.
    public string FirewallCheckedExe { get; set; } = "";

    // 403 + "currently not allowed" (조직 OAuth API 미활성) 첫 감지 시각 (UTC).
    // null = 현재 미감지 / 정상. 값이 있고 24h 이상 경과하면 안내문이 에스컬레이션 톤으로 전환된다.
    public DateTime? OAuthNotAllowedFirstSeenUtc { get; set; }

    // ===== 날씨 설정 (v1.29.0) =====
    public bool WeatherEnabled { get; set; } = false;
    public bool WeatherShowInTrayTooltip { get; set; } = true;
    public string WeatherLocationMode { get; set; } = "manual";
    public string WeatherLocationName { get; set; } = "";
    public string WeatherCountryCode { get; set; } = "";
    public double? WeatherLatitude { get; set; }
    public double? WeatherLongitude { get; set; }
    public string WeatherTimezone { get; set; } = "auto";
    public int WeatherRefreshIntervalMinutes { get; set; } = 30;
    public bool WeatherDailyForecastEnabled { get; set; } = true;
    public string WeatherDailyForecastTime { get; set; } = "07:30";
    public bool WeatherConditionAlertsEnabled { get; set; } = true;
    public int WeatherRainProbabilityThreshold { get; set; } = 70;
    public double WeatherHighTemperatureThresholdC { get; set; } = 33;
    public double WeatherLowTemperatureThresholdC { get; set; } = -10;
    public double WeatherWindSpeedThresholdKmh { get; set; } = 50;
    public bool WeatherOfficialAlertsEnabled { get; set; } = true;

    // ===== 날씨 데이터 소스 (v1.37.0) =====

    /// <summary>
    /// 예보 provider 선택. "auto" 면 순서대로 시도하고, provider Id 면 그 소스를 우선한다.
    /// 어느 값이든 응답이 없으면 다른 provider 로 폴백한다.
    /// </summary>
    public string WeatherForecastSource { get; set; } = WeatherService.AutoSource;

    /// <summary>
    /// Open-Meteo 예보 모델. "best_match" 면 좌표별 최적 모델을 API 가 고른다.
    /// 모델 선택을 지원하지 않는 provider 에서는 무시된다.
    /// </summary>
    public string WeatherForecastModel { get; set; } = OpenMeteoForecastProvider.AutoModel;

    /// <summary>
    /// 이 버전이 모르는 키(더 새 버전이 쓴 설정)를 그대로 들고 있다가 저장할 때 다시 쓴다(#89). 예전에는 옛 버전으로 되돌아가
    /// 한 번 저장하면 새 버전의 설정(예: v1.35.0 의 AutoUpdateAttemptedVersion)이 지워졌다. 설정 일부를 바꿔 새 객체를 만드는
    /// 곳(<c>MainViewModel.SaveSettings</c>)도 이 값을 옮겨 담는다.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? UnknownFields { get; set; }
}
