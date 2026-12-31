namespace ClaudeUsageTray.Services;

/// <summary>사용 속도와 시간 경과를 견준 결과. 색은 <see cref="Over"/> 에만 붙는다.</summary>
public enum PaceKind
{
    /// <summary>창 길이·초기화 시각을 몰라 견줄 수 없다 — 문장을 그리지 않는다.</summary>
    Unknown,
    /// <summary>창 초반이라 판정을 미룬다.</summary>
    Measuring,
    Under,
    OnPace,
    Over,
}

/// <summary>
/// 게이지 하나의 페이스(#403) — 예전에는 막대 툴팁에만 있던 판정을 화면에 문장으로 보이려고 묶었다.
/// <see cref="Text"/> 는 게이지 아래 한 문장("시간보다 13%p 여유"), <see cref="Tip"/> 은 시간·사용 비율까지 적은 툴팁이다.
/// 두 문구와 막대의 초과 색이 서로 다른 말을 하지 않게 한 번에 만든다.
/// </summary>
public sealed record GaugePace(PaceKind Kind, string Text, string Tip)
{
    public static GaugePace Unknown { get; } = new(PaceKind.Unknown, "", "");

    /// <summary>시간보다 앞서 쓰고 있다 — 막대의 앞선 부분과 문장을 경고색으로 그린다.</summary>
    public bool IsOver => Kind == PaceKind.Over;

    /// <summary>
    /// Input : 창이 지난 비율(모르면 null), 사용 비율 0~1, 판정해도 될 만큼 시간이 지났는지
    /// Output: 판정과 문구. 차이가 0.5%p 이하면 같은 속도로 본다(<see cref="Loc.PaceTip"/> 과 같은 기준).
    /// </summary>
    public static GaugePace From(double? timePercent, double usagePercent, bool settled)
    {
        var kind = Judge(timePercent, usagePercent, settled);
        var points = (int)Math.Round(Math.Abs(Math.Clamp(usagePercent, 0, 1) - (timePercent ?? 0)) * 100);
        return new GaugePace(kind, Loc.PaceSentence(kind, points), Loc.PaceTip(timePercent, usagePercent, settled));
    }

    private static PaceKind Judge(double? timePercent, double usagePercent, bool settled)
    {
        if (timePercent is not double time) return PaceKind.Unknown;
        if (!settled) return PaceKind.Measuring;
        var ahead = Math.Clamp(usagePercent, 0, 1) - Math.Clamp(time, 0, 1);
        return ahead > 0.005 ? PaceKind.Over : ahead < -0.005 ? PaceKind.Under : PaceKind.OnPace;
    }
}
