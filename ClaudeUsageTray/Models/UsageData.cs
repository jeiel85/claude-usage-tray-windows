using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClaudeUsageTray.Models;

public class UsageResponse
{
    [JsonPropertyName("five_hour")]
    public UsageWindow? FiveHour { get; set; }

    [JsonPropertyName("seven_day")]
    public UsageWindow? SevenDay { get; set; }

    // 모델 한정 주간 한도의 옛 자리 — 지금도 Sonnet 한도는 여기로만 오는 계정이 있다(#187, ClaudeModelLimits 참고).
    [JsonPropertyName("seven_day_opus")]
    public UsageWindow? SevenDayOpus { get; set; }

    [JsonPropertyName("seven_day_sonnet")]
    public UsageWindow? SevenDaySonnet { get; set; }

    [JsonPropertyName("extra_usage")]
    public ExtraUsage? ExtraUsage { get; set; }

    /// <summary>
    /// 한도 목록 원문(<c>limits[]</c>, #187). 문서화되지 않은 필드라 형식이 바뀌어도 기본 5시간·7일 조회까지
    /// 함께 실패하지 않도록 타입으로 묶지 않고 받아 두고, <c>ClaudeModelLimits</c> 가 관대하게 읽는다.
    /// </summary>
    [JsonPropertyName("limits")]
    public JsonElement Limits { get; set; }

    /// <summary>
    /// 추가 사용 금액의 새 자리(<c>spend</c>, 2026-11-27 실측 — <c>spend.limit.amount_minor</c> 가 <c>extra_usage.monthly_limit</c> 와 같은 값).
    /// 전체 모양의 실측 샘플이 없어 읽어서 그리지는 않고, <see cref="Services.ClaudeUsageShape"/> 가 <c>extra_usage</c> 가 빠지고
    /// 이것만 오는 변화를 감지하는 데만 쓴다(#353).
    /// </summary>
    [JsonPropertyName("spend")]
    public JsonElement Spend { get; set; }
}

// 필드마다 붙인 Lenient*Converter: 형식이 바뀐 값 하나 때문에 응답 전체(다른 게이지까지)를 잃지 않게 한다(#86, LenientJsonConverters.cs).
public class UsageWindow
{
    [JsonPropertyName("utilization")]
    [JsonConverter(typeof(LenientDoubleConverter))]
    public double Utilization { get; set; }

    [JsonPropertyName("resets_at")]
    [JsonConverter(typeof(LenientStringConverter))]
    public string? ResetsAt { get; set; }

    public double UsagePercent => Math.Min(1.0, Utilization / 100.0);

    public DateTimeOffset? ResetsAtParsed => ResetsAt != null
        ? DateTimeOffset.TryParse(ResetsAt, out var dt) ? dt : null
        : null;
}

public class ExtraUsage
{
    [JsonPropertyName("is_enabled")]
    [JsonConverter(typeof(LenientBooleanConverter))]
    public bool IsEnabled { get; set; }

    [JsonPropertyName("utilization")]
    [JsonConverter(typeof(LenientNullableDoubleConverter))]
    public double? Utilization { get; set; }

    [JsonPropertyName("used_credits")]
    [JsonConverter(typeof(LenientNullableDoubleConverter))]
    public double? UsedCredits { get; set; }

    [JsonPropertyName("monthly_limit")]
    [JsonConverter(typeof(LenientNullableDoubleConverter))]
    public double? MonthlyLimit { get; set; }

    /// <summary>
    /// 금액 통화(예: "USD", #351). 있으면 <see cref="UsedCredits"/>·<see cref="MonthlyLimit"/> 은 크레딧 개수가 아니라
    /// 통화 최소 단위다(2300 = $23.00, 같은 응답의 <c>spend.limit.amount_minor</c> 와 같은 값 — 2026-11-27 실측).
    /// </summary>
    [JsonPropertyName("currency")]
    [JsonConverter(typeof(LenientStringConverter))]
    public string? Currency { get; set; }

    /// <summary>최소 단위의 소수 자릿수(USD 는 2). 통화만 오고 이 값이 없으면 2 로 본다.</summary>
    [JsonPropertyName("decimal_places")]
    [JsonConverter(typeof(LenientNullableInt32Converter))]
    public int? DecimalPlaces { get; set; }

    /// <summary>꺼진 이유 — "out_of_credits" 등. 켜져 있으면 null.</summary>
    [JsonPropertyName("disabled_reason")]
    [JsonConverter(typeof(LenientStringConverter))]
    public string? DisabledReason { get; set; }

    [JsonPropertyName("user_disabled")]
    [JsonConverter(typeof(LenientBooleanConverter))]
    public bool UserDisabled { get; set; }

    [JsonPropertyName("spend_limit_reached")]
    [JsonConverter(typeof(LenientBooleanConverter))]
    public bool SpendLimitReached { get; set; }

    /// <summary>추가 사용을 한 번이라도 켰던 계정인가 — 꺼져 있어도 줄을 보일지 가르는 기준(#351).</summary>
    [JsonPropertyName("credits_ever_enabled")]
    [JsonConverter(typeof(LenientBooleanConverter))]
    public bool CreditsEverEnabled { get; set; }

    /// <summary>속성으로 받지 않은 필드 — 형식 변화 감지용(<see cref="Services.ClaudeUsageShape"/>, #361: 기간 필드가 생기는지).</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}

public class SessionStats
{
    public long TotalInputTokens { get; set; }
    public long TotalOutputTokens { get; set; }
    public long TotalCacheReadTokens { get; set; }
    public long TotalCacheWriteTokens { get; set; }
    public int SessionCount { get; set; }
    public DateTime LastActivity { get; set; }

    /// <summary>
    /// 오늘 기록이 있는 세션들의 상세. SessionCount 와 같은 것을 세지만, 목록으로 보여주려면
    /// 세션마다 어느 프로젝트·브랜치였는지가 필요하다. (이 PC 의 트랜스크립트 기준)
    /// </summary>
    public List<SessionInfo> Sessions { get; } = [];
    public bool HasRateLimitHit { get; set; }
    public string? RateLimitResetTime { get; set; }

    /// <summary>
    /// 오늘 로그에 찍힌 가장 최근 레이트 리밋 기록의 시각(UTC). 재시작하면 같은 기록을 다시 읽으므로,
    /// 알림 키를 "지금" 이 아니라 이 시각에 묶어야 같은 사건이 새 사건으로 둔갑하지 않는다(#175). 기록에 시각이 없으면 null.
    /// </summary>
    public DateTimeOffset? RateLimitAt { get; set; }

    /// <summary>
    /// 그 레이트 리밋 기록의 문구(<c>resets 3pm</c> 등)에서 읽은 풀리는 시각(#265). 알림 본문에 적는다. 못 읽으면 null.
    /// </summary>
    public DateTimeOffset? RateLimitResetAt { get; set; }

    // 시간대별(0~23시) 전체 토큰 집계
    public long[] HourlyTokens { get; } = new long[24];

    public long TotalTokens => TotalInputTokens + TotalOutputTokens;
    public long GrandTotal => TotalInputTokens + TotalOutputTokens + TotalCacheReadTokens + TotalCacheWriteTokens;
}

/// <summary>
/// 오늘 활동이 있었던 세션 하나. 트랜스크립트 파일(*.jsonl) 1개 = 세션 1개.
/// </summary>
public class SessionInfo
{
    /// <summary>세션 UUID. 트랜스크립트에 없으면 파일명으로 채운다.</summary>
    public string SessionId { get; set; } = "";

    /// <summary>세션이 실행된 작업 디렉터리(cwd). 목록의 이름·툴팁이 여기서 나온다.</summary>
    public string ProjectPath { get; set; } = "";

    /// <summary>마지막으로 기록된 git 브랜치. 워크트리 구분에 쓴다.</summary>
    public string GitBranch { get; set; } = "";

    /// <summary>첫 사용자 프롬프트 한 줄 요약 — 세션을 알아보게 하는 제목.</summary>
    public string Title { get; set; } = "";

    /// <summary>오늘 마지막 활동 시각(UTC).</summary>
    public DateTime LastActivityUtc { get; set; }

    /// <summary>오늘 이 세션이 쓴 토큰 합계(입력+출력+캐시).</summary>
    public long TotalTokens { get; set; }
}
