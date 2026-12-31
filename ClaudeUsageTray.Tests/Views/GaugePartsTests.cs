using ClaudeUsageTray.Services;
using ClaudeUsageTray.Views;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>게이지 부품의 계산(#403): 속도 판정, 막대에서 서비스 색으로 덮을 길이, 목록의 짧은 문구, 추이 차트.</summary>
[Collection("WpfTests")]
public class GaugePartsTests
{
    [Theory]
    [InlineData(null, 0.5, true, PaceKind.Unknown)]
    [InlineData(0.01, 0.5, false, PaceKind.Measuring)]
    [InlineData(0.55, 0.42, true, PaceKind.Under)]
    [InlineData(0.50, 0.504, true, PaceKind.OnPace)]
    [InlineData(0.20, 0.37, true, PaceKind.Over)]
    [InlineData(1.0, 1.3, true, PaceKind.OnPace)]   // 100% 를 넘겨 와도 100% 로 본다
    public void Pace_ComparesUsageWithElapsedTime(double? time, double usage, bool settled, PaceKind expected)
    {
        var pace = GaugePace.From(time, usage, settled);
        Assert.Equal(expected, pace.Kind);
        Assert.Equal(expected == PaceKind.Over, pace.IsOver);
        Assert.Equal(expected == PaceKind.Unknown, pace.Text.Length == 0);
    }

    [Theory]
    [InlineData("ko")]
    [InlineData("zh")]
    [InlineData("ja")]
    [InlineData("en")]
    public void PaceSentence_SaysHowFarApart_InEveryLanguage(string lang)
    {
        var original = Loc.CurrentLang;
        try
        {
            Loc.SetLanguage(lang);
            var over = GaugePace.From(0.20, 0.37, settled: true).Text;
            var under = GaugePace.From(0.55, 0.42, settled: true).Text;
            Assert.Contains("17", over);
            Assert.Contains("13", under);
            Assert.NotEqual(over.Replace("17", ""), under.Replace("13", ""));
        }
        finally { Loc.SetLanguage(original); }
    }

    [Theory]
    [InlineData(0.42, 0.55, false, true, 0.42)]   // 여유 — 전부 서비스 색
    [InlineData(0.37, 0.20, true, true, 0.20)]    // 앞섬 — 마커까지만
    [InlineData(0.37, 0.20, true, false, 0.37)]   // 시간선을 모르면 나누지 않는다
    [InlineData(0.10, 0.20, true, true, 0.10)]
    [InlineData(0.50, -1.0, true, true, 0.0)]
    public void Within_StopsAtTheMarkerOnlyWhenAhead(double value, double time, bool over, bool timeline, double expected) =>
        Assert.Equal(expected, GaugeTrack.Within(value, time, over, timeline), 6);

    [Theory]
    [InlineData(" · 2h 13m 후 초기화 (01-02 09:00)", "2h 13m 후 초기화")]
    [InlineData(" · 2h 13m 후 초기화", "2h 13m 후 초기화")]
    [InlineData("미사용", "미사용")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void ShortCaption_DropsTheSeparatorAndTheAbsoluteTime(string? label, string expected) =>
        Assert.Equal(expected, ProviderRow.ShortCaption(label));

    [Theory]
    [InlineData(0, 100, 0)]
    [InlineData(100, 100, 48)]
    [InlineData(50, 100, 24)]
    [InlineData(1, 1_000_000, 3)]   // 있다는 것은 보이게
    [InlineData(5, 0, 0)]
    public void BarHeight_ScalesToTheLargestValue(long value, long max, double expected) =>
        Assert.Equal(expected, UsageBars.BarHeight(value, max, 48), 6);

    [Theory]
    [InlineData(30, 100, 85)]
    [InlineData(30, 5, 0)]      // 왼쪽 끝
    [InlineData(30, 298, 270)]  // 오른쪽 끝
    [InlineData(400, 150, 0)]   // 차트보다 넓은 이름표
    public void LabelLeft_StaysInsideTheChart(double label, double center, double expected) =>
        Assert.Equal(expected, UsageBars.LabelLeft(label, center, 300), 6);
}
