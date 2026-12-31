using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 트레이 아이콘 그림(#403) — 앱 로고와 같은 270° 게이지. 크기는 지금 화면의 작은 아이콘 크기(16·20·24·32…)로 그려
/// Windows 가 늘리며 흐려지지 않게 한다. 색은 Theme.xaml 토큰만 쓴다(작업 표시줄이 밝아도 어두워도 보이는 색이다).
/// </summary>
internal static class TrayIconRenderer
{
    /// <summary>값을 모를 때(로그인 전·읽기 실패). 게이지 대신 물음표를 그린다 — 빈 게이지는 "0% 썼다" 로 읽힌다.</summary>
    public const double Unknown = -1;

    private const float StartAngle = 135;
    private const float SweepAngle = 270;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    /// <summary>
    /// Input : 사용률(0~1), 값을 모르면 <see cref="Unknown"/>
    /// Output: 지금 화면의 작은 아이콘 크기로 그린 아이콘. 부른 쪽이 Dispose 한다.
    /// </summary>
    public static Icon CreateIcon(double usage)
    {
        using var bitmap = Draw(usage, System.Windows.Forms.SystemInformation.SmallIconSize.Width);
        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    /// <summary>사용률에 따른 색 토큰 — 60% 부터 경고, 85% 부터 위험.</summary>
    internal static string ColorKey(double usage) =>
        usage < 0.6 ? "ClaudeBrush" : usage < 0.85 ? "WarningBrush" : "DangerBrush";

    /// <summary>한 변이 size 픽셀인 투명 바탕의 게이지.</summary>
    internal static Bitmap Draw(double usage, int size)
    {
        var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        if (usage < 0)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var font = new Font("Segoe UI", size * 0.8f, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(Theme.DrawingColor("TextSecondary"));
            using var format = new StringFormat(StringFormat.GenericTypographic)
            {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            };
            g.DrawString("?", font, brush, new RectangleF(0, 0, size, size), format);
            return bitmap;
        }

        var thickness = Math.Max(3f, size * 0.2f);
        var inset = thickness / 2 + size * 0.02f;
        // 아래가 열린 호라 그림이 위로 쏠려 보인다 — 조금 내려 가운데에 둔다.
        var arc = new RectangleF(inset, inset + size * 0.04f, size - inset * 2, size - inset * 2);

        using (var track = new Pen(Theme.DrawingColor("FocusBrush"), thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(track, arc, StartAngle, SweepAngle);

        var filled = (float)Math.Clamp(usage, 0, 1) * SweepAngle;
        if (filled > 0)
        {
            using var fill = new Pen(Theme.DrawingColor(ColorKey(usage)), thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(fill, arc, StartAngle, filled);
        }
        return bitmap;
    }
}
