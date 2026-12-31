using System.Drawing;
using System.IO;
using ClaudeUsageTray.Tests.ViewModels;
using ClaudeUsageTray.Views;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>#403: 트레이 아이콘은 화면이 요구하는 크기·토큰 색으로, 우클릭 메뉴는 앱 언어로 나온다.</summary>
[Collection("WpfTests")]
public class TrayIconAndMenuTests
{
    [Theory]
    [InlineData(0.0, "ClaudeBrush")]
    [InlineData(0.59, "ClaudeBrush")]
    [InlineData(0.6, "WarningBrush")]
    [InlineData(0.84, "WarningBrush")]
    [InlineData(0.85, "DangerBrush")]
    [InlineData(1.2, "DangerBrush")]
    public void ColorKey_FollowsUsage(double usage, string expected) =>
        Assert.Equal(expected, TrayIconRenderer.ColorKey(usage));

    [Theory]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(32)]
    public async Task Gauge_FillsMoreAsUsageGrows_AtEverySize(int size)
    {
        await WpfTestHost.RunAsync(() =>
        {
            Assert.Equal(0, Count(0));
            Assert.True(Count(0.2) > 0);
            Assert.True(Count(0.5) > Count(0.2));

            int Count(double usage)
            {
                using var bitmap = TrayIconRenderer.Draw(usage, size);
                Assert.Equal(size, bitmap.Width);
                var fill = Theme.DrawingColor("ClaudeBrush");
                var n = 0;
                for (var x = 0; x < size; x++)
                    for (var y = 0; y < size; y++)
                        if (bitmap.GetPixel(x, y).ToArgb() == fill.ToArgb()) n++;
                return n;
            }
        });
    }

    [Fact]
    public async Task Unknown_IsDrawnWithoutAGauge()
    {
        await WpfTestHost.RunAsync(() =>
        {
            using var unknown = TrayIconRenderer.Draw(TrayIconRenderer.Unknown, 16);
            using var empty = TrayIconRenderer.Draw(0, 16);
            Assert.Equal(0, unknown.GetPixel(1, 8).A);   // 게이지 호가 지나는 자리
            Assert.True(empty.GetPixel(1, 8).A > 0);
        });
    }

    /// <summary>CUT_UI_SNAPSHOT_DIR 이 있으면 밝은·어두운 작업 표시줄 위의 아이콘을 8배로 키워 저장한다.</summary>
    [RequiresEnvironmentFact("CUT_UI_SNAPSHOT_DIR")]
    public async Task RenderTrayIcons()
    {
        await WpfTestHost.RunAsync(() =>
        {
            double[] values = [TrayIconRenderer.Unknown, 0, 0.1, 0.42, 0.7, 0.95];
            using var sheet = new Bitmap(values.Length * 144, 288);
            using var g = Graphics.FromImage(sheet);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            using var dark = new SolidBrush(Color.FromArgb(28, 28, 28));
            using var light = new SolidBrush(Color.FromArgb(238, 238, 238));
            g.FillRectangle(dark, 0, 0, sheet.Width, 144);
            g.FillRectangle(light, 0, 144, sheet.Width, 144);
            for (var i = 0; i < values.Length; i++)
            {
                using var icon = TrayIconRenderer.Draw(values[i], 16);
                g.DrawImage(icon, new Rectangle(i * 144 + 8, 8, 128, 128));
                g.DrawImage(icon, new Rectangle(i * 144 + 8, 152, 128, 128));
            }
            sheet.Save(Path.Combine(Environment.GetEnvironmentVariable("CUT_UI_SNAPSHOT_DIR")!, "tray-icons.png"));
        });
    }
}
