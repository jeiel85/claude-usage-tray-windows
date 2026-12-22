using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace ClaudeUsageTray.Tests;

/// <summary>
/// 앱 아이콘 원본 네 곳이 같은 그림인지 본다(#377): <c>mobile/store/icon.svg</c>, <c>docs/assets/icon.svg</c>,
/// 휴대폰 <c>ic_launcher_background/foreground.xml</c>, 테마 아이콘 <c>ic_launcher_monochrome.xml</c>.
/// 손으로 같이 고치는 파일이라 하나를 빠뜨리면 스토어와 휴대폰의 아이콘이 달라진다. 비트맵은 <c>tools/make-icons.py</c> 가 만든다.
/// </summary>
public class AppIconSourceTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

    /// <summary>한 겹: 경로 데이터와 그라데이션(모양·좌표·"위치 색" 정지점).</summary>
    private sealed record Layer(string Path, string Gradient);

    private static string Root()
    {
        var root = Environment.GetEnvironmentVariable("CUT_REPO_ROOT") is { Length: > 0 } env ? new DirectoryInfo(env) : null;
        var dir = root ?? new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "claude-usage-tray-windows.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Drawable(string name) => Path.Combine(Root(), "mobile", "app", "src", "main", "res", "drawable", name);

    private static string Normalize(string path) => Regex.Replace(path.Trim(), @"\s+", " ");

    private static string Number(string value) => double.Parse(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    private static string Describe(string kind, IEnumerable<string> coordinates, IEnumerable<(string Offset, string Color)> stops) =>
        $"{kind} {string.Join(",", coordinates.Select(Number))}: " +
        string.Join(" ", stops.Select(s => $"{Number(s.Offset)}={s.Color.ToUpperInvariant()}"));

    private static List<Layer> SvgLayers(string file)
    {
        var doc = XDocument.Load(file);
        var gradients = doc.Descendants(Svg + "defs").Elements().ToDictionary(g => (string)g.Attribute("id")!, g => Describe(
            g.Name.LocalName == "radialGradient" ? "radial" : "linear",
            (g.Name.LocalName == "radialGradient" ? new[] { "cx", "cy", "r" } : ["x1", "y1", "x2", "y2"]).Select(a => (string)g.Attribute(a)!),
            g.Elements(Svg + "stop").Select(s => ((string)s.Attribute("offset")!, (string)s.Attribute("stop-color")!))));
        string Fill(XElement e) => gradients[Regex.Match((string)e.Attribute("fill")!, @"^url\(#(\w+)\)$").Groups[1].Value];
        return doc.Root!.Elements().Where(e => e.Name.LocalName is "path" or "rect")
            // 문서용 그림의 바탕만 모서리가 둥근 사각형이다 — 전체 채움 경로와 같은 바탕으로 본다.
            .Select(e => new Layer(e.Name.LocalName == "rect" ? "M0,0 H108 V108 H0 Z" : Normalize((string)e.Attribute("d")!), Fill(e)))
            .ToList();
    }

    private static List<Layer> VectorLayers(string file) =>
        XDocument.Load(file).Root!.Elements("path").Select(p =>
        {
            var g = p.Descendants("gradient").Single();
            var radial = (string)g.Attribute(Android + "type")! == "radial";
            return new Layer(Normalize((string)p.Attribute(Android + "pathData")!), Describe(
                radial ? "radial" : "linear",
                (radial ? new[] { "centerX", "centerY", "gradientRadius" } : ["startX", "startY", "endX", "endY"]).Select(a => (string)g.Attribute(Android + a)!),
                g.Elements("item").Select(i =>
                {
                    var color = (string)i.Attribute(Android + "color")!;
                    Assert.StartsWith("#FF", color, StringComparison.OrdinalIgnoreCase); // 불투명 — SVG 에는 알파가 없다
                    return ((string)i.Attribute(Android + "offset")!, "#" + color[3..]);
                })));
        }).ToList();

    [Fact]
    public void EveryIconSource_DrawsTheSamePicture()
    {
        var store = SvgLayers(Path.Combine(Root(), "mobile", "store", "icon.svg"));
        Assert.Equal(4, store.Count); // 바탕, 트랙, 사용량, 바늘

        Assert.Equal(store, SvgLayers(Path.Combine(Root(), "docs", "assets", "icon.svg")));
        Assert.Equal(store, [.. VectorLayers(Drawable("ic_launcher_background.xml")), .. VectorLayers(Drawable("ic_launcher_foreground.xml"))]);

        // 테마 아이콘은 한 색이라 사용량 호를 빼고 트랙과 바늘만 그린다.
        var mono = XDocument.Load(Drawable("ic_launcher_monochrome.xml")).Root!.Elements("path")
            .Select(p => Normalize((string)p.Attribute(Android + "pathData")!));
        Assert.Equal([store[1].Path, store[3].Path], mono);
    }

    [Fact]
    public void ExeIcon_HasEverySize()
    {
        var ico = File.ReadAllBytes(Path.Combine(Root(), "ClaudeUsageTray", "icon.ico"));
        var sizes = Enumerable.Range(0, BitConverter.ToUInt16(ico, 4)).Select(i => ico[6 + 16 * i] is 0 ? 256 : ico[6 + 16 * i]);
        Assert.Equal([16, 20, 24, 32, 40, 48, 64, 128, 256], sizes);
    }
}
