using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>
/// 디자인 토큰 규칙(<c>DESIGN.md</c>, #392): 색은 <c>Views/Theme.xaml</c> 에만 적고, 휴대폰 <c>Palette</c> 와 값이 같으며,
/// 글자색은 놓이는 면에서 읽혀야 한다. 원문을 읽어 검사하므로 창을 띄우지 않는다.
/// </summary>
public class ThemeRuleTests
{
    private static readonly string[] Surfaces = ["BgBrush", "InputBrush", "CardBrush", "HoverBrush"];

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "claude-usage-tray-windows.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static string ViewsDir() => Path.Combine(RepoRoot(), "ClaudeUsageTray", "Views");

    private static Dictionary<string, string> Tokens()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        return XDocument.Load(Path.Combine(ViewsDir(), "Theme.xaml")).Descendants()
            .Where(e => e.Name.LocalName == "SolidColorBrush")
            .ToDictionary(e => (string)e.Attribute(x + "Key")!, e => ((string)e.Attribute("Color")!).TrimStart('#'));
    }

    [Fact]
    public void Views_DoNotSpellOutColours()
    {
        var files = Directory.GetFiles(ViewsDir(), "*.xaml").Where(f => Path.GetFileName(f) != "Theme.xaml")
            .Append(Path.Combine(RepoRoot(), "ClaudeUsageTray", "App.xaml"))
            .Concat(Directory.GetFiles(ViewsDir(), "*.cs").Where(f => Path.GetFileName(f) != "Theme.cs")); // 토큰을 읽어 바꾸는 통로
        var raw = new Regex("\"#[0-9A-Fa-f]{3,8}\"|Color\\.From(Rgb|Argb)\\(|Foreground=\"White\"");
        var found = files.SelectMany(f => File.ReadLines(f).Select((line, i) => (f, line, i)))
            .Where(l => raw.IsMatch(l.line))
            .Select(l => $"{Path.GetFileName(l.f)}:{l.i + 1} {l.line.Trim()}").ToList();
        Assert.True(found.Count == 0, "use a Views/Theme.xaml key instead (DESIGN.md):\n" + string.Join("\n", found));
    }

    [Theory]
    [InlineData("TextPrimary")]
    [InlineData("TextBody")]
    [InlineData("TextSecondary")]
    [InlineData("TextDim")]
    [InlineData("SuccessBrush")]
    [InlineData("WarningBrush")]
    [InlineData("DangerBrush")]
    public void TextColours_AreReadableOnEverySurface(string text)
    {
        var tokens = Tokens();
        foreach (var surface in Surfaces) AssertContrast(tokens, text, surface);
    }

    [Theory]
    [InlineData("OnPrimaryBrush", "PrimaryBrush")]
    [InlineData("OnPrimaryBrush", "PrimaryPressedBrush")]
    [InlineData("TextPrimary", "RaisedBrush")]
    [InlineData("OnServiceBrush", "ClaudeBrush")]
    [InlineData("OnServiceBrush", "CodexBrush")]
    [InlineData("OnServiceBrush", "OpenCodeBrush")]
    [InlineData("OnServiceBrush", "DeepSeekBrush")]
    [InlineData("OnServiceBrush", "AntigravityBrush")]
    public void LabelsOnFilledShapes_AreReadable(string text, string fill) => AssertContrast(Tokens(), text, fill);

    /// <summary>휴대폰은 같은 제품으로 보여야 한다 — 한쪽만 바꾸면 여기서 걸린다.</summary>
    [Fact]
    public void PhonePalette_UsesTheSameValues()
    {
        var kotlin = File.ReadAllText(Path.Combine(RepoRoot(), "mobile", "app", "src", "main", "java", "io", "github",
            "jeiel85", "claudeusage", "ui", "Theme.kt"));
        var tokens = Tokens();
        string Phone(string pattern) => Regex.Match(kotlin, pattern + @"\s*Color\(0xFF([0-9A-F]{6})\)").Groups[1].Value;

        (string Phone, string Pc)[] values =
        [
            ("Card", "BgBrush"), ("CardBorder", "LineBrush"), ("Raised", "RaisedBrush"), ("Line", "LineStrongBrush"),
            ("Track", "TrackBrush"), ("Text", "TextPrimary"), ("TextSoft", "TextSecondary"), ("TextDim", "TextDim"),
            ("Primary", "PrimaryBrush"), ("OnPrimary", "OnPrimaryBrush"),
            ("Ok", "SuccessBrush"), ("Warn", "WarningBrush"), ("Danger", "DangerBrush"),
        ];
        foreach (var (phone, pc) in values)
            Assert.True(tokens[pc] == Phone($@"val {phone} ="), $"Palette.{phone} != {pc}");

        (string Provider, string Pc)[] services =
        [
            ("claude", "ClaudeBrush"), ("codex", "CodexBrush"), ("opencode", "OpenCodeBrush"),
            ("100milionseek", "DeepSeekBrush"), ("antigravity", "AntigravityBrush"),
        ];
        foreach (var (provider, pc) in services)
            Assert.True(tokens[pc] == Phone($"\"{provider}\" ->"), $"forProvider({provider}) != {pc}");
    }

    private static void AssertContrast(Dictionary<string, string> tokens, string text, string surface)
    {
        double a = Luminance(tokens[text]), b = Luminance(tokens[surface]);
        var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        Assert.True(ratio >= 4.5, $"{text} on {surface} is {ratio:F2}:1, needs 4.5:1");
    }

    private static double Luminance(string rgb)
    {
        double Channel(int at)
        {
            var c = int.Parse(rgb.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(0) + 0.7152 * Channel(2) + 0.0722 * Channel(4);
    }
}
