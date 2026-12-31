using CommunityToolkit.Mvvm.ComponentModel;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;

namespace ClaudeUsageTray.ViewModels;

/// <summary>
/// 할당량 게이지 한 칸(한도 × 창)의 화면 상태 — Antigravity 의 모델 그룹별 창, Codex 의 추가 한도(#182),
/// Claude 의 모델 한정 한도(#187)가 함께 쓴다.
/// 퍼센트·이름은 조회할 때 정해지지만 리셋 카운트다운과 시간선 마커는 매초 움직이므로,
/// 행을 통째로 다시 만들지 않고 <see cref="UpdateTimeProgress"/> 로 제자리에서 갱신한다.
/// </summary>
public sealed partial class QuotaGaugeRow : ObservableObject
{
    /// <summary>행이 속한 한도의 식별자 (Antigravity: 버킷 ID "gemini-weekly", Codex: 한도 ID, Claude: "weekly:fable").</summary>
    public string Key { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public double UsagePercent { get; init; }        // 0..1
    public DateTimeOffset? ResetAt { get; init; }

    /// <summary>사용량·잔량 요약 ("70% 사용 · 잔량 30%") — Antigravity(Claude·Codex 주 게이지 #224 규칙)는 라벨 툴팁에, 추가 한도는 이름 툴팁(<see cref="NameTip"/>)에, DeepSeek 행은 막대 아래에 표시한다.</summary>
    public string Summary { get; init; } = "";

    /// <summary>창 길이. 모르면 null — 시간선 마커를 그리지 않는다.</summary>
    public TimeSpan? Window { get; init; }

    /// <summary>그룹 헤더(같은 그룹의 첫 번째 행에만 채움). 비어 있으면 헤더를 그리지 않는다.</summary>
    public string GroupHeader { get; init; } = "";

    /// <summary>그룹에 포함된 모델 요약(그룹 첫 번째 행에만 채움). 비어 있으면 줄이 접힌다.</summary>
    public string GroupModelsSummary { get; init; } = "";

    /// <summary>두 번째 이후 그룹의 첫 번째 행이면 true — 그룹 사이 구분선을 그린다.</summary>
    public bool HasGroupSeparator { get; init; }

    /// <summary>그룹 안에서 쓰는 짧은 행 이름("5시간", "주간"). 비어 있으면 <see cref="DisplayName"/> 을 그대로 쓴다.</summary>
    public string ShortLabel { get; init; } = "";

    /// <summary>화면 행 라벨 — 그룹 안에서는 <see cref="ShortLabel"/>, 그 외에는 <see cref="DisplayName"/>.</summary>
    public string EffectiveRowLabel => string.IsNullOrEmpty(ShortLabel) ? DisplayName : ShortLabel;

    /// <summary>말줄임될 수 있는 목록 행의 이름 툴팁 — 전체 이름과 사용·잔량 요약.</summary>
    public string NameTip => string.IsNullOrEmpty(Summary) ? DisplayName : $"{DisplayName}\n{Summary}";

    /// <summary>resetTime 이 없고 사용량 0% 인 창에 "미사용" 라벨을 표시할지 여부(Antigravity 미사용 버킷).</summary>
    public bool ShowUnusedWhenNoReset { get; init; }

    /// <summary>
    /// 팝업 막대가 새로 만들어진 행에서도 이전 길이부터 차오르게 쓰는 이름(#325, <c>GaugeAnimation.Key</c>).
    /// 한 한도에 창이 여럿일 수 있어 창 길이까지 넣는다.
    /// </summary>
    public string AnimationKey => $"{Key}|{Window?.TotalMinutes}";

    [ObservableProperty] private string _resetAtLabel = "";

    /// <summary>시간 대비 사용 속도 — Claude·Codex 게이지와 같은 문장·툴팁·초과 색.</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(PaceTip))] private GaugePace _pace = GaugePace.Unknown;

    /// <summary>게이지 툴팁 — 시간·사용 비율까지 적은 페이스 한 줄.</summary>
    public string PaceTip => Pace.Tip;

    /// <summary>공급자 화면 맨 위에 크게 그리는 게이지인가(#403) — 목록의 첫 행 하나만 true 다.</summary>
    public bool IsLead { get; init; }

    [ObservableProperty] private bool _hasTimeline = false;
    [ObservableProperty] private double _timePercent = 0.0;

    /// <summary>
    /// 시간선이 없는 빈 행 — 간단히 보기 마커가 "값을 낸 행이 없음" 일 때 묶는 자리(#361). null 경로에 묶으면 바인딩 진단이
    /// 디버그 출력에 남는다. 누구도 갱신하지 않으므로 늘 마커를 숨긴다.
    /// </summary>
    internal static QuotaGaugeRow NoTimeline { get; } = new();

    /// <summary>
    /// 추가 한도 창 목록을 게이지 행으로 만든다 — Codex 추가 한도(#182)와 Claude 모델 한정 한도(#187)가 같은 규칙을 탄다.
    /// 행 이름은 "한도 이름 · 창"("이미지 생성 · 주간", "Fable · 주간")이고, 한도 이름을 부르는 법만 공급자가 정한다.
    /// 리셋 시각이 이미 지난 창은 지금 창을 설명하지 않으므로 뺀다.
    /// </summary>
    internal static IReadOnlyList<QuotaGaugeRow> BuildRows(
        IEnumerable<AdditionalQuotaWindow> windows, Func<AdditionalQuotaWindow, string> limitName,
        DateTimeOffset now, bool showAbsoluteResetTime)
    {
        var rows = new List<QuotaGaugeRow>();
        foreach (var window in windows)
        {
            if (UsageCalculator.IsWindowEnded(window.ResetAt, now)) continue;

            var row = new QuotaGaugeRow
            {
                Key = window.LimitId,
                DisplayName = Loc.AdditionalQuotaLabel(limitName(window), window.WindowMinutes),
                UsagePercent = window.UsagePercent,
                Summary = Loc.UsageSummary(window.UsagePercent),
                ResetAt = window.ResetAt,
                Window = window.WindowMinutes is int minutes && minutes > 0 ? TimeSpan.FromMinutes(minutes) : null,
            };
            row.UpdateTimeProgress(now, showAbsoluteResetTime);
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>
    /// "초기화 절대 시간 표시" 설정을 Claude·Codex·OpenCode 와 같은 방식으로 라벨에 반영한다.
    /// 행 이름("그룹 · 창")이 길어 절대 시각과 함께라면 잘릴 수 있지만, 이름 TextBlock 이
    /// 이미 CharacterEllipsis + 전체 이름 툴팁으로 그 경우를 감당하도록 되어 있다(#139).
    /// </summary>
    internal void UpdateTimeProgress(DateTimeOffset now, bool showAbsoluteResetTime)
    {
        ResetAtLabel = ResetAt is null && ShowUnusedWhenNoReset && UsagePercent <= 0
            ? Loc.AntigravityUnusedWindow
            : UsageCalculator.FormatResetLabel(ResetAt, false, showAbsoluteResetTime, now);

        var window = Window ?? TimeSpan.Zero;
        var progress = UsageCalculator.TimeProgress(ResetAt, window, now);
        HasTimeline = progress.HasValue;
        TimePercent = progress ?? 0;
        // 창 초반에는 페이스 판정을 유보한다 — 하한은 Codex 와 같은 창 길이의 1/60(5시간→5분, 주간→2.8시간).
        Pace = GaugePace.From(progress, UsagePercent,
            UsageCalculator.IsPaceSettled(progress, window, window / 60));
    }
}
