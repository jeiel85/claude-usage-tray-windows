using System;
using System.Collections.Generic;

namespace ClaudeUsageTray.Models;

/// <summary>
/// quota 버킷 하나.
/// Antigravity 의 retrieveUserQuotaSummary 응답에서 모델 그룹(Gemini / Claude·GPT)별로
/// 주간·5시간 창이 각각 이 형식으로 온다.
/// </summary>
public sealed class AntigravityModelQuota
{
    /// <summary>버킷 식별자. 예: "gemini-weekly", "3p-5h".</summary>
    public string ModelId { get; init; } = "";

    /// <summary>창 종류. Summary 응답에서는 "weekly" 또는 "5h".</summary>
    public string TokenType { get; init; } = "";

    public double RemainingFraction { get; init; }           // 0.0 ~ 1.0 (잔여 비율)
    public DateTimeOffset? ResetTime { get; init; }

    /// <summary>
    /// 서버가 내려준 표시 이름. 예: "Gemini Models · Weekly Limit".
    /// 비어 있으면 화면에서 <see cref="ModelId"/> 를 사람이 읽을 형태로 바꿔 쓴다
    /// (구버전이 동기화로 올린 모델별 값이 이 경우다).
    /// </summary>
    public string DisplayName { get; init; } = "";

    /// <summary>
    /// 버킷이 속한 그룹의 서버 표시 이름. 예: "Gemini 4 Argon".
    /// 앱이 이름을 모르는 그룹(모델 하나에만 걸린 한도 등, #204)을 "그룹 이름 · 창" 으로 부르는 데 쓴다.
    /// 그룹 없이 온 버킷이나 이 필드가 없던 버전이 동기화로 올린 값에서는 비어 있다.
    /// </summary>
    public string GroupName { get; init; } = "";

    /// <summary>
    /// 그룹에 포함된 모델 안내(서버의 <c>groups[].description</c>).
    /// 예: "Models within this group: Gemini 4 Neon, …". 그룹 없이 온 버킷이나 구버전 동기화에서는 비어 있다.
    /// </summary>
    public string GroupDescription { get; init; } = "";
}

/// <summary>
/// Antigravity 전체 스냅샷 — 모델 N개 + tier 정보.
/// MainViewModel 이 RefreshAntigravityInternalAsync 에서 채워서 UI 에 노출.
/// </summary>
public sealed class AntigravitySnapshot
{
    public bool HasData { get; init; }
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// 조회하지 못한 이유가 "이 PC 에는 볼 것이 없다" 인 경우 true.
    /// Antigravity 미설치·미로그인·세션 만료가 여기 해당하며, 화면에는 빨간 오류 대신 섹션 숨김으로 나타난다.
    /// 실패 사유를 문구로 판별하면 문구를 고칠 때 조용히 깨지므로 스냅샷이 직접 들고 있는다.
    /// </summary>
    public bool IsInformational { get; init; }
    public string? TierName { get; init; }                   // 예: "Gemini Code Assist"
    public string? PaidTierName { get; init; }               // 예: "Gemini Code Assist in Google One AI Pro"

    /// <summary>
    /// Google AI 크레딧 잔액 — loadCodeAssist 의 <c>paidTier.availableCredits</c> 중 GOOGLE_ONE_AI 항목의 합.
    /// 한도를 다 쓴 뒤 일부 모델을 계속 쓰는 데 차감된다. 크레딧 대상이 아닌 계정(무료 등)이면 null,
    /// 대상이지만 다 쓴 경우는 0 이다.
    /// </summary>
    public long? AiCredits { get; init; }

    /// <summary>
    /// Google AI 크레딧 초과 사용에 필요한 최소 잔액 — <c>paidTier.availableCredits[].minimumCreditAmountForUsage</c>.
    /// 없으면 null.
    /// </summary>
    public long? AiCreditsMinimum { get; init; }

    /// <summary>
    /// 로그인한 Google 계정 이메일(자격 증명의 <c>id_token_email</c>). 휴대폰 카드를 계정별로 합치는 키로만 쓴다.
    /// 읽지 못하면 null.
    /// </summary>
    public string? UserEmail { get; init; }
    public IReadOnlyList<AntigravityModelQuota> Models { get; init; } = Array.Empty<AntigravityModelQuota>();
}
