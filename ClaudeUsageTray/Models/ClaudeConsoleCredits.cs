namespace ClaudeUsageTray.Models;

/// <summary>
/// Claude Console(platform.claude.com) 개인 조직의 프로모션 크레딧 합계(#354) — Max 구독에 딸린 "API credit (Max)" 등.
/// 금액은 통화 최소 단위(<see cref="Exponent"/> = 2 면 5780 = $57.80). claude.ai 구독의 추가 사용(<c>extra_usage</c>)과는 다른 돈이다.
/// </summary>
public sealed record ClaudeConsoleCredits(
    long RemainingMinor,
    long GrantedMinor,
    int Exponent,
    string Currency,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? GrantedAt = null)
{
    /// <summary>
    /// 이 PC 가 이 값을 Console 에서 읽은 시각(UTC). 캐시(10분)나 일시 실패 때 그대로 보이는 값도 처음 읽은 시각을 들고 다녀,
    /// 휴대폰·동기화가 크레딧을 고를 때 갱신 시각이 아니라 실제로 읽은 시각으로 비교한다(PR #371 리뷰). 모르면 null.
    /// </summary>
    public DateTimeOffset? ReadAtUtc { get; init; }

    /// <summary>
    /// 시간선 위치(0..1, #359) — 지급 시각(<see cref="GrantedAt"/>)부터 만료(<see cref="ExpiresAt"/>)까지 지난 비율.
    /// 둘 중 하나라도 없거나 기간 밖이면 null — 마커를 숨긴다(위치를 지어내지 않는다).
    /// </summary>
    public double? TimeProgress(DateTimeOffset now) =>
        GrantedAt is { } granted && ExpiresAt is { } expires && expires > granted
            ? Services.UsageCalculator.TimeProgress(expires, expires - granted, now)
            : null;

    /// <summary>게이지 값(0..1) — 쓴 비율. 다른 게이지처럼 쓸수록 찬다.</summary>
    public double UsedFraction => GrantedMinor > 0
        ? Math.Clamp((GrantedMinor - RemainingMinor) / (double)GrantedMinor, 0, 1)
        : 0;
}

public enum ClaudeConsoleSessionState
{
    /// <summary>이 PC 에서 Console 을 연결한 적이 없다 — 아무것도 그리지 않는다.</summary>
    NotConnected,
    /// <summary>읽었다. 프로모션 크레딧이 없으면 <see cref="ClaudeConsoleReadResult.Credits"/> 가 null.</summary>
    Ok,
    /// <summary>Console 세션이 풀렸다 — 다시 연결해야 한다.</summary>
    SignedOut,
    /// <summary>응답을 못 받았거나 예상 밖의 응답이었다. 로그인 여부를 단정할 수 없다.</summary>
    Unavailable,
}

/// <summary>
/// 이번 달 API 키 하나의 비용(#382). 금액은 센트 단위 소수(<c>analytics/cost</c> 의 <c>cost.amount</c>, 1045.4504 = $10.45).
/// <see cref="KeyId"/> 가 null 이면 키에 묶이지 않은 비용.
/// </summary>
public sealed record ConsoleKeyCost(string? KeyId, string? Name, decimal AmountMinor, long? Requests);

/// <summary>이번 달(UTC 월초~지금) 키별 비용 — 금액 큰 순. Console 키 목록의 '비용' 칸과 같은 값이고 크레딧 차감 내역이 아니다.</summary>
public sealed record ConsoleKeyCostReport(IReadOnlyList<ConsoleKeyCost> Keys, string Currency, DateTimeOffset? RefreshedAt)
{
    public decimal TotalMinor => Keys.Sum(k => k.AmountMinor);

    /// <summary>뒤 페이지를 다 읽지 못해 빠진 키가 있을 수 있다(#384) — 합계가 실제보다 적을 수 있다고 알린다.</summary>
    public bool Incomplete { get; init; }
}

public sealed record ConsoleKeyCostResult(ClaudeConsoleSessionState State, ConsoleKeyCostReport? Report = null, string? Error = null)
{
    public static ConsoleKeyCostResult NotConnected { get; } = new(ClaudeConsoleSessionState.NotConnected);
    public static ConsoleKeyCostResult SignedOut { get; } = new(ClaudeConsoleSessionState.SignedOut);
    public static ConsoleKeyCostResult Ok(ConsoleKeyCostReport report) => new(ClaudeConsoleSessionState.Ok, report);
    public static ConsoleKeyCostResult Failed(string error) => new(ClaudeConsoleSessionState.Unavailable, null, error);
}

public sealed record ClaudeConsoleReadResult(ClaudeConsoleSessionState State, ClaudeConsoleCredits? Credits = null)
{
    public static ClaudeConsoleReadResult NotConnected { get; } = new(ClaudeConsoleSessionState.NotConnected);
    public static ClaudeConsoleReadResult SignedOut { get; } = new(ClaudeConsoleSessionState.SignedOut);
    public static ClaudeConsoleReadResult Unavailable { get; } = new(ClaudeConsoleSessionState.Unavailable);
    public static ClaudeConsoleReadResult Ok(ClaudeConsoleCredits? credits) => new(ClaudeConsoleSessionState.Ok, credits);
}
