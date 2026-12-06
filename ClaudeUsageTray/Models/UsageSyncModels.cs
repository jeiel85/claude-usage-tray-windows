using System.Text.Json.Serialization;

namespace ClaudeUsageTray.Models;

public static class UsageSyncSchema
{
    /// <summary>
    /// 스냅샷 계약 버전. <c>IsValidSnapshot</c> 이 정확히 일치하는 버전만 받아들이므로,
    /// 이 값을 올리면 구버전과 신버전 PC 가 서로의 스냅샷을 통째로 무시한다(롤아웃 중 동기화 단절).
    /// 따라서 필드 <b>추가</b>만으로 끝나는 변경에는 올리지 않는다 — System.Text.Json 은 모르는 필드를
    /// 무시하고 없는 필드는 기본값으로 두므로 양방향 호환된다. 기존 필드의 의미가 바뀔 때만 올린다.
    /// </summary>
    public const int CurrentVersion = 1;
}

public sealed class UsageSyncSnapshot
{
    public int SchemaVersion { get; set; } = UsageSyncSchema.CurrentVersion;
    public string AccountHash { get; set; } = "";
    public string Provider { get; set; } = "";
    public string DeviceId { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public string LocalDate { get; set; } = "";
    public DateTimeOffset ObservedAtUtc { get; set; }
    public UsageSyncQuotaSnapshot? Quota { get; set; }
    public UsageSyncLocalTotals LocalTotals { get; set; } = new();
    public string ErrorKind { get; set; } = "";
    public string Source { get; set; } = "local";

    /// <summary>
    /// 보낸 PC 가 지금 계정에 붙인 별명(#313, Claude 만). 그 PC 에 별명 기록이 없으면 null — 예전 PC 의 스냅샷에도 없다.
    /// 필드 추가라 <see cref="UsageSyncSchema.CurrentVersion"/> 은 올리지 않는다(예전 PC 는 무시한다).
    /// </summary>
    public UsageSyncAccountAlias? AccountAlias { get; set; }

    /// <summary>
    /// 보낸 PC 가 로그인한 계정 식별자의 해시(#113·#363, Codex·Antigravity) — <c>UsageSyncService.BuildAccountIdHash</c>.
    /// 이 provider 들은 로그인하지 않은 PC 도 읽을 수 있게 폴더(<see cref="AccountHash"/>)를 계정 없이 묶으므로, 받는 PC 가
    /// 자기 계정과 다른 값을 이 필드로 거른다. 모르면(로그인 안 함·예전 PC) null — 받는 쪽은 같은 계정으로 본다.
    /// 필드 추가라 스키마 버전은 그대로다.
    /// </summary>
    public string? AccountIdHash { get; set; }
}

/// <summary>
/// PC 간 동기화로 주고받는 계정 별명(#313). 받는 PC 는 <c>KeyHash</c> 가 자기 별명 키의 해시와 같을 때만,
/// 더 최근에 바뀐 쪽을 따른다(<see cref="Services.AccountAlias.Wins"/>). 스냅샷의 <c>AccountHash</c> 는 조직 단위라
/// 팀 조직에서는 다른 사람의 스냅샷도 같은 묶음으로 오기 때문에 키 해시를 따로 싣는다.
/// </summary>
public sealed class UsageSyncAccountAlias
{
    /// <summary>별명 키(Claude <c>orgUuid|accountUuid</c>)의 해시 — <c>UsageSyncService.BuildAccountHash("claude", 키)</c>.</summary>
    public string KeyHash { get; set; } = "";

    /// <summary>별명. 빈 문자열이면 그 PC 에서 별명을 지웠다는 뜻이다.</summary>
    public string Alias { get; set; } = "";

    /// <summary>별명을 바꾼 시각(UTC). v1.70.0 에서 넣고 그 뒤 바꾸지 않은 별명은 가장 옛 시각.</summary>
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

/// <summary>
/// 계정 단위 할당량 스냅샷 — 같은 계정이면 어느 PC 에서 봐도 같은 값이라 기기 간 공유가 성립한다.
/// (기기별로 계산되는 값 — 예: 로컬 토큰 합계 대비 목표치 — 은 여기 담지 않는다. <see cref="UsageSyncLocalTotals"/> 참고)
/// </summary>
public sealed class UsageSyncQuotaSnapshot
{
    public bool HasData { get; set; }
    public DateTimeOffset? ObservedAtUtc { get; set; }
    public double ShortUsagePercent { get; set; }
    public DateTimeOffset? ShortResetAt { get; set; }
    public bool IsShortResetEstimated { get; set; }
    public double LongUsagePercent { get; set; }
    public DateTimeOffset? LongResetAt { get; set; }
    public double? ExtraUsagePercent { get; set; }
    public bool ExtraUsageEnabled { get; set; }
    public bool ExtraHasLimit { get; set; }
    public string ExtraCreditsLabel { get; set; } = "";

    /// <summary>
    /// Claude <c>extra_usage</c> 원재료(#353). 받는 PC 가 <see cref="ExtraCreditsLabel"/>(보낸 PC 의 언어로 만든 완성 문구) 대신
    /// 자기 언어로 문구를 만들고, 언어를 바꾸면 다음 조회를 기다리지 않고 다시 만든다. 줄을 보이지 않을 계정이거나
    /// 이 필드가 없던 버전이 올린 스냅샷이면 null — 그때는 <see cref="ExtraCreditsLabel"/> 을 그대로 쓴다.
    /// </summary>
    public UsageSyncExtraUsage? ExtraUsage { get; set; }
    public string PlanType { get; set; } = "";

    // 창 길이 — 시간선 마커 위치는 (리셋 시각 - 창 길이) 로 역산하므로 받는 쪽에서도 반드시 필요하다.
    // Codex 는 계정에 따라 5시간이 아니라 주간 창을 쓰기 때문에 하드코딩할 수 없다.
    public int? ShortWindowMinutes { get; set; }
    public int? LongWindowMinutes { get; set; }
    public bool HasLongWindow { get; set; }

    // Antigravity 전용 — 모델별 잔여 할당량 목록. 다른 provider 에서는 비어 있다.
    public string TierName { get; set; } = "";
    public string PaidTierName { get; set; } = "";
    public UsageSyncModelQuota[] Models { get; set; } = [];

    /// <summary>Google AI 크레딧 잔액(계정 단위). 크레딧 대상이 아니거나 이 필드가 없던 버전이 올린 스냅샷이면 null.</summary>
    public long? AiCredits { get; set; }

    /// <summary>Google AI 크레딧 초과 사용 최소 잔액(계정 단위). 없거나 구버전 스냅샷이면 null.</summary>
    public long? AiCreditsMinimum { get; set; }

    // OpenCode Go 전용 — 공식 웹 콘솔이 제공한 계정 단위 할당량만 담는다.
    // 인증 쿠키·워크스페이스 URL 같은 로그인 정보는 동기화하지 않는다.
    public UsageSyncOpenCodeQuota? OpenCode { get; set; }

    // 기본 창 말고 따로 걸린 한도의 창 목록 — Codex: 이미지 생성 등 추가 한도(#182), Claude: 모델 한정 한도(#187).
    // 다른 provider 에서는 비어 있다.
    public UsageSyncAdditionalQuota[] AdditionalQuotas { get; set; } = [];

    /// <summary>
    /// Claude Console 프로모션 크레딧(#365). 휴대폰 피드에만 싣는다 — 공유 폴더·PC 동기화 스냅샷에서는 늘 null
    /// (Console 은 그 PC 의 앱 전용 웹 세션으로 읽는 값이라 다른 PC 가 이어 받을 기준이 없다).
    /// </summary>
    public UsageSyncConsoleCredits? ConsoleCredits { get; set; }

    /// <summary>
    /// Codex 크레딧 잔액(#365). 휴대폰 피드와 공유 폴더·PC 직접 동기화(#353)에 싣는다 — 계정 단위라 Direct API 로 읽지 못한 PC 가
    /// 같은 계정 PC 의 값을 보인다. 이 PC 가 Direct API 로 읽지 못했으면 null.
    /// </summary>
    public UsageSyncCodexCredits? CodexCredits { get; set; }

    /// <summary>
    /// 크레딧(<see cref="ConsoleCredits"/>·<see cref="CodexCredits"/>)을 이 PC 가 읽은 시각(UTC). 할당량 조회가 실패해 크레딧만 새로 읽힌
    /// 스냅샷을 직전 할당량에 이으면 <see cref="ObservedAtUtc"/> 는 옛 할당량 시각이라, 받는 쪽은 크레딧을 고를 때 이 시각을 먼저 본다
    /// (여러 PC 중 가장 최근 크레딧). 크레딧이 없거나 이 필드가 없던 버전이 올린 스냅샷이면 null — 그때는 <see cref="ObservedAtUtc"/>.
    /// </summary>
    public DateTimeOffset? CreditsObservedAtUtc { get; set; }

    /// <summary>얕은 복사 — 배열·하위 객체는 함께 쓴다(이 타입을 다루는 코드는 그것들을 고치지 않고 새로 만든다).</summary>
    public UsageSyncQuotaSnapshot ShallowCopy() => (UsageSyncQuotaSnapshot)MemberwiseClone();

    /// <summary>
    /// 직전 할당량을 이을 때 이번에 새로 읽은 크레딧을 얹는다(#367, PR #368 리뷰). 할당량 조회는 실패했어도 Console·Codex 크레딧은
    /// 따로 읽혀 크레딧만 담긴 쿼터(HasData=false)로 온다 — 직전 쿼터를 그대로 이으면 그 안의 옛 크레딧(또는 없음)이 나간다.
    /// 휴대폰 피드·공유 폴더·PC 동기화가 모두 이 규칙으로 잇는다. 직전 쿼터는 이미 나간 값일 수 있으므로 고치지 않고 복사본에 얹는다.
    /// 새 크레딧이 없으면 직전 쿼터 그대로.
    /// </summary>
    public UsageSyncQuotaSnapshot WithCreditsFrom(UsageSyncQuotaSnapshot? incoming)
    {
        if (incoming is null || (incoming.ConsoleCredits is null && incoming.CodexCredits is null))
            return this;
        var copy = ShallowCopy();
        copy.ConsoleCredits = incoming.ConsoleCredits ?? ConsoleCredits;
        copy.CodexCredits = incoming.CodexCredits ?? CodexCredits;
        // 새 크레딧의 시각을 따른다 — 직전 쿼터의 할당량 시각을 물려받으면 방금 읽은 크레딧이 옛 값처럼 보인다.
        copy.CreditsObservedAtUtc = incoming.CreditsObservedAtUtc ?? CreditsObservedAtUtc;
        return copy;
    }
}

/// <summary>Claude 추가 사용 원재료 — <see cref="Models.ExtraUsage"/> 의 표시에 쓰는 값만(금액은 통화 최소 단위).</summary>
public sealed class UsageSyncExtraUsage
{
    public bool IsEnabled { get; set; }
    public double? Utilization { get; set; }
    public double? UsedCredits { get; set; }
    public double? MonthlyLimit { get; set; }
    public string? Currency { get; set; }
    public int? DecimalPlaces { get; set; }
    public string? DisabledReason { get; set; }
    public bool UserDisabled { get; set; }
    public bool SpendLimitReached { get; set; }
    public bool CreditsEverEnabled { get; set; }

    public static UsageSyncExtraUsage? From(ExtraUsage? extra) => extra is null ? null : new()
    {
        IsEnabled = extra.IsEnabled,
        Utilization = extra.Utilization,
        UsedCredits = extra.UsedCredits,
        MonthlyLimit = extra.MonthlyLimit,
        Currency = extra.Currency,
        DecimalPlaces = extra.DecimalPlaces,
        DisabledReason = extra.DisabledReason,
        UserDisabled = extra.UserDisabled,
        SpendLimitReached = extra.SpendLimitReached,
        CreditsEverEnabled = extra.CreditsEverEnabled,
    };

    public ExtraUsage ToExtraUsage() => new()
    {
        IsEnabled = IsEnabled,
        Utilization = Utilization,
        UsedCredits = UsedCredits,
        MonthlyLimit = MonthlyLimit,
        Currency = Currency,
        DecimalPlaces = DecimalPlaces,
        DisabledReason = DisabledReason,
        UserDisabled = UserDisabled,
        SpendLimitReached = SpendLimitReached,
        CreditsEverEnabled = CreditsEverEnabled,
    };
}

/// <summary>Console 프로모션 크레딧 합계 — <see cref="ClaudeConsoleCredits"/> 와 같은 값(금액은 통화 최소 단위).</summary>
public sealed class UsageSyncConsoleCredits
{
    public long RemainingMinor { get; set; }
    public long GrantedMinor { get; set; }
    /// <summary>소수 자릿수(2 면 5780 = 57.80).</summary>
    public int Exponent { get; set; }
    public string Currency { get; set; } = "";
    public DateTimeOffset? ExpiresAt { get; set; }
    /// <summary>만료일을 정한 지급분의 지급 시각 — 시간선의 시작. 모르면 null.</summary>
    public DateTimeOffset? GrantedAt { get; set; }

    public static UsageSyncConsoleCredits? From(ClaudeConsoleCredits? credits) => credits is null ? null : new()
    {
        RemainingMinor = credits.RemainingMinor,
        GrantedMinor = credits.GrantedMinor,
        Exponent = credits.Exponent,
        Currency = credits.Currency,
        ExpiresAt = credits.ExpiresAt,
        GrantedAt = credits.GrantedAt,
    };
}

/// <summary>Codex 크레딧 — <see cref="Models.CodexCredits"/> 와 같은 값.</summary>
public sealed class UsageSyncCodexCredits
{
    public decimal Balance { get; set; }
    public bool Unlimited { get; set; }

    public static UsageSyncCodexCredits? From(CodexCredits? credits) =>
        credits is null ? null : new() { Balance = credits.Balance, Unlimited = credits.Unlimited };
}

/// <summary>추가 한도의 창 하나(계정 단위) — <see cref="AdditionalQuotaWindow"/> 와 같은 값.</summary>
public sealed class UsageSyncAdditionalQuota
{
    public string LimitId { get; set; } = "";
    public string LimitName { get; set; } = "";
    public double UsagePercent { get; set; }
    public DateTimeOffset? ResetAt { get; set; }
    public int? WindowMinutes { get; set; }
    public DateTimeOffset? ObservedAt { get; set; }
}

/// <summary>Antigravity 의 모델 한 개짜리 할당량 행(계정 단위).</summary>
public sealed class UsageSyncModelQuota
{
    public string ModelId { get; set; } = "";
    public double RemainingFraction { get; set; }
    public DateTimeOffset? ResetAt { get; set; }

    /// <summary>서버가 내려준 표시 이름. 이 필드가 없던 버전이 올린 스냅샷에서는 비어 있다.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>창 종류("weekly", "5h"). 받는 쪽에서 이름을 자기 언어로 부르는 데 쓴다.</summary>
    public string Window { get; set; } = "";

    /// <summary>
    /// 서버가 준 그룹 이름("Gemini 4 Argon"). 받는 쪽이 모르는 그룹을 "그룹 이름 · 창" 으로 부르는 데 쓴다(#204).
    /// 이 필드가 없던 버전이 올린 스냅샷에서는 비어 있고, 그 버전은 모르는 필드를 무시하므로 스키마 버전은 그대로 둔다.
    /// </summary>
    public string GroupName { get; set; } = "";

    /// <summary>서버가 준 그룹 포함 모델 설명. 없거나 구버전 스냅샷이면 빈 문자열.</summary>
    public string GroupDescription { get; set; } = "";

    /// <summary>
    /// 창 길이(분, #272) — 시간선 마커 계산에 쓰는 PC 규칙(<c>AntigravityUsageMonitor.ResolveWindowLength</c>)의 결과를 그대로
    /// 실어 휴대폰이 규칙을 다시 구현하지 않게 한다. 모르면 null(마커 없음). 이 필드가 없던 버전의 스냅샷에서도 null.
    /// </summary>
    public int? WindowMinutes { get; set; }
}

public sealed class UsageSyncOpenCodeQuota
{
    public UsageSyncOpenCodeQuotaWindow Rolling { get; set; } = new();
    public UsageSyncOpenCodeQuotaWindow Weekly { get; set; } = new();
    public UsageSyncOpenCodeQuotaWindow Monthly { get; set; } = new();

    // 아래는 같은 콘솔 관측에 든 요금제·구독·크레딧 정보다. 이 필드들이 없던 버전이 올린 스냅샷에서는
    // 비어 있고, 그 버전은 모르는 필드를 무시하므로 스키마 버전은 그대로 둔다.

    /// <summary>요금제("go"·"go-plus").</summary>
    public string? Product { get; set; }
    public bool ExtraUsageEnabled { get; set; }
    public decimal? CreditsUsd { get; set; }
    /// <summary>
    /// 구독 상태 이름(<see cref="OpenCodeGoSubscriptionStatus"/>). 숫자로 두면 나중에 값이 늘었을 때
    /// 이전 버전이 엉뚱한 상태로 읽으므로 이름으로 싣고, 모르는 이름은 받는 쪽에서 정상 갱신으로 본다.
    /// </summary>
    public string? Subscription { get; set; }
    public DateTimeOffset? PeriodEndsAt { get; set; }
}

public sealed class UsageSyncOpenCodeQuotaWindow
{
    public double UsagePercent { get; set; }
    public DateTimeOffset ResetAt { get; set; }

    /// <summary>창 길이(분, #272) — 롤링 300·주간 10080·월간은 리셋 한 달 전부터(<c>OpenCodeViewModel</c> 의 길이 규칙). 구버전 스냅샷은 null.</summary>
    public int? WindowMinutes { get; set; }
}

public sealed class UsageSyncLocalTotals
{
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheWriteTokens { get; set; }
    public int SessionCount { get; set; }
    public int RequestCount { get; set; }
    public long[] HourlyTokens { get; set; } = new long[24];

    [JsonIgnore]
    public bool HasData =>
        InputTokens != 0 ||
        OutputTokens != 0 ||
        CacheReadTokens != 0 ||
        CacheWriteTokens != 0 ||
        SessionCount != 0 ||
        RequestCount != 0 ||
        HourlyTokens.Any(static value => value != 0);
}

/// <summary>
/// 할당량 후보 묶음(<c>UsageSyncService.SelectQuotaCandidates</c>).
/// <paramref name="Fresh"/>: 신선도 기준 안의 최신 값(창이 아직 유효한 것만).
/// <paramref name="LastObserved"/>: 신선도를 무시한 최근 24시간 안의 최신 관측 — 게이지로 못 쓰더라도
/// "다른 PC 가 언제 마지막으로 관측했는지" 안내에 쓴다.
/// <paramref name="LastResort"/>: <paramref name="LastObserved"/> 중 창이 아직 유효해 게이지에 써도 되는 것.
/// </summary>
public sealed record UsageSyncQuotaCandidates(
    UsageSyncSnapshot? Fresh,
    UsageSyncSnapshot? LastObserved,
    UsageSyncSnapshot? LastResort)
{
    public static UsageSyncQuotaCandidates None { get; } = new(null, null, null);

    /// <summary>신선한 값이 있으면 그것, 없으면 창이 유효한 최후 관측.</summary>
    public UsageSyncSnapshot? Selected => Fresh ?? LastResort;
}

public sealed record UsageSyncReadDiagnostic(string Path, string Reason);

public sealed class UsageSyncReadResult
{
    public IReadOnlyList<UsageSyncSnapshot> Snapshots { get; init; } = [];
    public IReadOnlyList<UsageSyncReadDiagnostic> Diagnostics { get; init; } = [];
}

public sealed class UsageSyncMergedLocalTotals
{
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheWriteTokens { get; set; }
    public int SessionCount { get; set; }
    public int RequestCount { get; set; }
    public long[] HourlyTokens { get; set; } = new long[24];
    public int DeviceCount { get; set; }
    public DateTimeOffset? LatestObservedAtUtc { get; set; }

    public bool HasData => DeviceCount > 0;
}
