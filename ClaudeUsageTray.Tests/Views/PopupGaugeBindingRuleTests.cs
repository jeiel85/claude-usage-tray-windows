using System.IO;
using System.Xml.Linq;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>
/// 팝업 게이지 묶음 규칙(#322, #325, #359, #403). 막대는 <c>Views/Controls.xaml</c> 의 <c>GaugeTrack</c> 틀 한 곳에서만 그리고,
/// 팝업은 <c>QuotaGauge</c>·<c>ProviderRow</c>·<c>GaugeTrack</c> 만 놓는다. 새 공급자 게이지를 손수 짜면 그 막대만 차오르지 않거나
/// 시간선·초과 색이 빠진다. 템플릿 안의 행까지 보려고 XAML 원문을 읽는다(실행 중 트리에는 항목이 있을 때만 행이 생긴다).
/// </summary>
public class PopupGaugeBindingRuleTests
{
    private const string ViewsNs = "clr-namespace:ClaudeUsageTray.Views";
    private const string WpfNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static string ViewXamlPath(string file)
    {
        var root = Environment.GetEnvironmentVariable("CUT_REPO_ROOT") is { Length: > 0 } env ? new DirectoryInfo(env) : null;
        var dir = root ?? new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "claude-usage-tray-windows.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "ClaudeUsageTray", "Views", file);
    }

    private static string PopupXamlPath() => ViewXamlPath("UsagePopup.xaml");

    private static XDocument Popup() => XDocument.Load(PopupXamlPath(), LoadOptions.SetLineInfo);

    private static int Line(XElement e) => ((System.Xml.IXmlLineInfo)e).LineNumber;

    private static List<XElement> Gauges(XContainer doc, params string[] kinds) =>
        doc.Descendants().Where(e => e.Name.NamespaceName == ViewsNs && kinds.Contains(e.Name.LocalName)).ToList();

    private static XElement GaugeTrackTemplate()
    {
        var doc = XDocument.Load(ViewXamlPath("Controls.xaml"), LoadOptions.SetLineInfo);
        return doc.Descendants(XName.Get("ControlTemplate", WpfNs)).Single(t => (string?)t.Attribute("TargetType") == "views:GaugeTrack");
    }

    [Fact]
    public void Popup_DrawsBarsOnlyThroughTheSharedGauges()
    {
        var doc = Popup();
        foreach (var raw in doc.Descendants().Where(e => e.Name.LocalName is "ProgressBar" or "TimelineMarker"))
            Assert.Fail($"UsagePopup.xaml:{Line(raw)} {raw.Name.LocalName} — use views:QuotaGauge, views:ProviderRow or views:GaugeTrack");
        Assert.NotEmpty(Gauges(doc, "QuotaGauge"));
        Assert.NotEmpty(Gauges(doc, "ProviderRow"));
    }

    /// <summary>막대 두 겹(사용량·시간 이내)이 모두 GaugeAnimation 으로 묶여야 같이 차오른다(#322). 한 겹만 바뀌면 어긋나 보인다.</summary>
    [Fact]
    public void EveryBarInTheGaugeTemplate_IsBoundThroughGaugeAnimation()
    {
        var bars = GaugeTrackTemplate().Descendants(XName.Get("ProgressBar", WpfNs)).ToList();
        Assert.Equal(2, bars.Count);
        foreach (var bar in bars)
        {
            Assert.True(bar.Attribute("Value") is null, $"Controls.xaml:{Line(bar)} ProgressBar sets Value directly");
            Assert.Empty(bar.Elements(XName.Get("ProgressBar.Value", WpfNs)));
            Assert.True(bar.Attributes().Any(a => a.Name.LocalName == "GaugeAnimation.Value"),
                $"Controls.xaml:{Line(bar)} ProgressBar is not bound through views:GaugeAnimation.Value");
            Assert.True(bar.Attributes().Any(a => a.Name.LocalName == "GaugeAnimation.Key"),
                $"Controls.xaml:{Line(bar)} ProgressBar has no views:GaugeAnimation.Key");
        }
    }

    // 목록 행은 새로고침마다 새로 만들어지므로 이름이 있어야 이전 길이에서 차오른다(#325).
    // 이름 앞말은 목록마다 달라야 다른 목록의 같은 한도 ID 를 이어 받지 않는다.
    [Fact]
    public void EveryListRowGauge_HasAGaugeKeyWithItsOwnScope()
    {
        var rows = Popup().Descendants(XName.Get("DataTemplate", WpfNs)).SelectMany(t => Gauges(t, "QuotaGauge", "GaugeTrack")).ToList();
        Assert.NotEmpty(rows);

        var scopes = new List<string>();
        foreach (var row in rows)
        {
            var key = (string?)row.Attribute("GaugeKey");
            Assert.True(key is not null, $"UsagePopup.xaml:{Line(row)} list row gauge has no GaugeKey");
            var scope = System.Text.RegularExpressions.Regex.Match(key!, @"StringFormat='([^':]+):\{0\}'").Groups[1].Value;
            Assert.True(scope.Length > 0, $"UsagePopup.xaml:{Line(row)} GaugeKey needs StringFormat='<list>:{{0}}': {key}");
            scopes.Add(scope);
        }
        Assert.Equal(scopes.Count, scopes.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void BarStyles_DoNotSetValue()
    {
        var valueSetters = XDocument.Load(ViewXamlPath("Controls.xaml")).Descendants(XName.Get("Style", WpfNs))
            .Where(s => (string?)s.Attribute("TargetType") == "ProgressBar")
            .SelectMany(s => s.Descendants(XName.Get("Setter", WpfNs)))
            .Where(s => (string?)s.Attribute("Property") == "Value");
        Assert.Empty(valueSetters);
    }

    /// <summary>
    /// 크레딧 줄마다 자기 표시 설정을 본다(#354) — 체크를 끄면 그 줄의 Style 에 False → Collapsed 트리거가 있어야 숨는다.
    /// </summary>
    [Theory]
    [InlineData("ClaudeExtraUsageRow", "ShowClaudeExtraCredits")]
    [InlineData("ClaudeConsoleCreditsRow", "ShowConsoleCredits")]
    [InlineData("ClaudeConsoleReconnectRow", "ShowConsoleCredits")]
    [InlineData("CodexCreditsRow", "ShowCodexCredits")]
    [InlineData("AntigravityAiCreditsRow", "ShowAntigravityCredits")]
    public void CreditRows_FollowTheirOwnDisplaySetting(string rowName, string setting)
    {
        var doc = XDocument.Load(PopupXamlPath());
        const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        var row = doc.Descendants().Single(e => (string?)e.Attribute(XName.Get("Name", XamlNs)) == rowName);
        var hides = row.Elements().Where(e => e.Name.LocalName.EndsWith(".Style"))
            .SelectMany(s => s.Descendants(XName.Get("DataTrigger", WpfNs)))
            .Any(t => (string?)t.Attribute("Binding") == $"{{Binding {setting}}}" && (string?)t.Attribute("Value") == "False"
                && t.Descendants(XName.Get("Setter", WpfNs)).Any(s => (string?)s.Attribute("Value") == "Collapsed"));
        Assert.True(hides, $"{rowName} must collapse when {setting} is false");
    }

    /// <summary>
    /// 구분선 규칙(#354, UI_GUIDELINES "구분선"): 1px 가로선은 빈 게이지 트랙(4px, 같은 색)과 헷갈려, 게이지 영역 안이나 바로 뒤에 두면
    /// 0% 막대로 읽혔다(Antigravity 크레딧 위, Codex 이미지 생성 아래, Claude 7일 추이 위).
    /// </summary>
    [Fact]
    public void HorizontalRules_AppearOnlyWhereTheyCannotPassForAGauge()
    {
        var doc = XDocument.Load(PopupXamlPath(), LoadOptions.SetLineInfo);
        const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        string[] allowed = [];   // 지금은 하나도 없다 — 블록은 여백과 제목으로 나눈다
        var rules = doc.Descendants(XName.Get("Border", WpfNs))
            .Where(b => (string?)b.Attribute("Height") is "1" or "2");
        foreach (var rule in rules)
        {
            var name = (string?)rule.Attribute(XName.Get("Name", XamlNs));
            var line = ((System.Xml.IXmlLineInfo)rule).LineNumber;
            Assert.True(name != null && allowed.Contains(name),
                $"UsagePopup.xaml:{line} horizontal rule — separate blocks with spacing instead (docs/UI_GUIDELINES.md)");
        }
    }

    /// <summary>
    /// #357: ChatGPT <c>conversation/init</c> 의 <c>limits_progress</c> 는 이미지를 만든 뒤에도 늘 요금제 최대치와 "지금 + 24시간" 을
    /// 돌려준다(2026-11-27 실측) — 남은 횟수가 아니라 "120회 남음" 이 틀린 정보였다. 줄을 되살리지 않는다.
    /// </summary>
    [Fact]
    public void ChatGptImageGenerationRow_StaysRemoved()
    {
        var text = File.ReadAllText(PopupXamlPath());
        Assert.DoesNotContain("CodexImageGenerationRow", text);
        Assert.DoesNotContain("ImageGenerationRemaining", text);
    }

    /// <summary>
    /// #359·#403: 큰 게이지·목록 행·고정 화면·크레딧 줄까지 모든 게이지가 시간선을 묶고, 한도 게이지는 속도 판정도 묶는다.
    /// 예전에는 시간선이 빠진 막대, 앞선 부분의 경고색이 Claude 에만 있는 막대가 생겼다. 기간을 알 수 없는 막대만 이름으로 뺀다(이유는 XAML 주석).
    /// </summary>
    [Fact]
    public void EveryGauge_BindsItsTimelineAndPace()
    {
        const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        // Claude 추가 사용: extra_usage·spend 응답에 기간·초기화 시각이 없다(2026-11-30 실측).
        string[] noTimeline = ["ClaudeExtraUsageBar"];

        foreach (var gauge in Gauges(Popup(), "QuotaGauge", "ProviderRow", "GaugeTrack"))
        {
            var name = (string?)gauge.Attribute(XName.Get("Name", XamlNs));
            string[] required = gauge.Name.LocalName switch
            {
                "QuotaGauge" => ["Value", "Fill", "Label", "Reset", "TimePercent", "HasTimeline", "Pace"],
                "ProviderRow" => ["Value", "Fill", "Tint", "Mark", "Title", "TimePercent", "HasTimeline", "IsOver"],
                _ when name != null && noTimeline.Contains(name) => ["Value", "Fill", "Caption"],
                _ => ["Value", "Fill", "Caption", "TimePercent", "HasTimeline"],
            };
            foreach (var property in required)
                Assert.True(gauge.Attribute(property) is not null,
                    $"UsagePopup.xaml:{Line(gauge)} {gauge.Name.LocalName} does not set {property}");
        }
    }

    /// <summary>게이지 부품은 받은 값을 막대까지 전부 넘긴다 — 하나라도 빠지면 그 모양만 시간선·초과 색이 사라진다.</summary>
    [Fact]
    public void GaugeTemplates_PassEverythingToTheTrack()
    {
        var doc = XDocument.Load(ViewXamlPath("Controls.xaml"), LoadOptions.SetLineInfo);
        var tracks = Gauges(doc, "GaugeTrack");
        Assert.Equal(4, tracks.Count);   // 큰 게이지 · 줄 · 목록 줄 · 공급자 줄
        foreach (var track in tracks)
            foreach (var property in new[] { "Value", "Fill", "TimePercent", "HasTimeline", "IsOver", "Caption" })
                Assert.True(track.Attribute(property) is not null, $"Controls.xaml:{Line(track)} GaugeTrack does not set {property}");
    }

    /// <summary>#237: 시간선 마커는 막대 틀에 하나이고, 창 길이를 모르면 숨는다.</summary>
    [Fact]
    public void TimelineMarker_IsDrawnOnceAndHiddenWithoutATimeline()
    {
        var template = GaugeTrackTemplate();
        var marker = Assert.Single(template.Descendants(XName.Get("TimelineMarker", ViewsNs)));
        Assert.NotNull(marker.Attribute("Percent"));
        Assert.Equal("Collapsed", (string?)marker.Attribute("Visibility"));
        var shows = template.Descendants(XName.Get("Trigger", WpfNs))
            .Single(t => (string?)t.Attribute("Property") == "HasTimeline" && (string?)t.Attribute("Value") == "True");
        Assert.Contains(shows.Elements(XName.Get("Setter", WpfNs)),
            x => (string?)x.Attribute("TargetName") == "PART_Marker" && (string?)x.Attribute("Value") == "Visible");
    }
}
