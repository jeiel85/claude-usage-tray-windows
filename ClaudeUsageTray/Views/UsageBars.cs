using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ClaudeUsageTray.Services;
using Size = System.Windows.Size;
using Point = System.Windows.Point;

namespace ClaudeUsageTray.Views;

/// <summary>막대 하나 — 아래 이름표(빈 문자열이면 없음), 툴팁, 값, 지금 날짜·시각인지.</summary>
internal sealed record UsageBar(string Label, string Tip, long Value, bool IsCurrent);

/// <summary>
/// 사용 추이 막대 차트(#403). 값이 하나인 차트라 범례가 없고, 지금 막대만 서비스 색이며 지난 막대는 어두운 색이다.
/// 막대마다 배경 칸을 깔지 않는다 — 칸이 막대보다 눈에 띄어 추이가 읽히지 않았다. 대신 바닥선 하나와 가장 큰 막대의 값으로 크기를 읽는다.
/// 정확한 값은 막대 칸 전체(막대보다 넓은 영역)에 붙인 툴팁에 있다.
/// </summary>
internal static class UsageBars
{
    private const double ValueHeight = 14;
    private const double LabelHeight = 16;
    private const double MaxBarWidth = 22;
    private const double MinBarHeight = 3;

    /// <summary>
    /// Input : 가장 큰 값 대비 높이를 정할 값, 최댓값, 막대 영역 높이
    /// Output: 막대 높이. 0 은 0(그리지 않음), 아주 작은 값도 있다는 것은 보이게 최소 3
    /// </summary>
    internal static double BarHeight(long value, long max, double area) =>
        value <= 0 || max <= 0 ? 0 : Math.Max(MinBarHeight, (double)value / max * area);

    /// <summary>
    /// Input : 이름표 폭, 칸 가운데, 차트 너비
    /// Output: 이름표 왼쪽 자리 — 칸 가운데에 두되 차트 밖으로 나가지 않게 민다
    /// </summary>
    internal static double LabelLeft(double labelWidth, double center, double chartWidth) =>
        Math.Clamp(center - labelWidth / 2, 0, Math.Max(0, chartWidth - labelWidth));

    public static void Draw(Canvas canvas, IReadOnlyList<UsageBar> bars)
    {
        canvas.Children.Clear();
        var width = canvas.ActualWidth;
        if (bars.Count == 0 || width <= 0) return;

        var area = canvas.Height - ValueHeight - LabelHeight;
        var baseline = ValueHeight + area;
        var slot = width / bars.Count;
        var barWidth = Math.Min(MaxBarWidth, Math.Max(2, slot - Math.Max(2, slot * 0.18)));
        var max = bars.Max(b => b.Value);
        var peak = max > 0 ? bars.ToList().FindIndex(b => b.Value == max) : -1;

        for (var i = 0; i < bars.Count; i++)
        {
            var bar = bars[i];
            var center = slot * i + slot / 2;
            var height = BarHeight(bar.Value, max, area);

            if (height > 0)
            {
                var shape = new Path
                {
                    Data = TopRounded(center - barWidth / 2, baseline - height, barWidth, height),
                    Fill = Theme.Brush(bar.IsCurrent ? "ClaudeBrush" : "ClaudeDimBrush"),
                    IsHitTestVisible = false,
                };
                canvas.Children.Add(shape);
            }

            if (i == peak)
                AddText(canvas, UsageCalculator.FormatTokenShort(bar.Value), "TextSecondary", center, baseline - height - ValueHeight, width);
            if (bar.Label.Length > 0)
                AddText(canvas, bar.Label, bar.IsCurrent ? "TextPrimary" : "TextDim", center, baseline + 3, width);

            canvas.Children.Add(HitArea(slot * i, slot, canvas.Height, bar.Tip));
        }

        canvas.Children.Add(new Line
        {
            X1 = 0, X2 = width, Y1 = baseline + 0.5, Y2 = baseline + 0.5,
            Stroke = Theme.Brush("LineBrush"), StrokeThickness = 1, SnapsToDevicePixels = true, IsHitTestVisible = false,
        });
    }

    private static Border HitArea(double left, double width, double height, string tip)
    {
        var area = new Border { Width = width, Height = height, Background = System.Windows.Media.Brushes.Transparent, ToolTip = tip };
        ToolTipService.SetInitialShowDelay(area, 150);
        ToolTipService.SetBetweenShowDelay(area, 0);
        Canvas.SetLeft(area, left);
        return area;
    }

    private static void AddText(Canvas canvas, string text, string brush, double center, double top, double chartWidth)
    {
        var label = new TextBlock { Text = text, FontSize = 10, Foreground = Theme.Brush(brush), IsHitTestVisible = false };
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(label, LabelLeft(label.DesiredSize.Width, center, chartWidth));
        Canvas.SetTop(label, top);
        canvas.Children.Add(label);
    }

    /// <summary>위쪽만 둥근 막대 — 바닥선에 붙은 쪽은 각지게 둔다.</summary>
    private static StreamGeometry TopRounded(double x, double y, double width, double height)
    {
        var r = Math.Min(Math.Min(4, width / 2), height);
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(new Point(x, y + height), isFilled: true, isClosed: true);
            g.LineTo(new Point(x, y + r), false, false);
            g.ArcTo(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
            g.LineTo(new Point(x + width - r, y), false, false);
            g.ArcTo(new Point(x + width, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
            g.LineTo(new Point(x + width, y + height), false, false);
        }
        geometry.Freeze();
        return geometry;
    }
}
