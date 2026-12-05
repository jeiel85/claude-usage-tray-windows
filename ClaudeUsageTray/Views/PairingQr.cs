using System.Windows.Media;
using System.Windows.Media.Imaging;
using QRCoder;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 휴대폰 연결 창의 페어링 QR 비트맵(#251).
/// 페어링 링크는 경로 전부와 LAN 인증서 지문을 담아 수백~천 자라 QR 이 77~109칸으로 촘촘하다. 예전에는 칸당 6px PNG 를
/// 216 DIP 칸에 줄여 넣어 칸이 2px 안팎, 그것도 2px·3px 로 들쭉날쭉해져(모니터 위 모아레) 휴대폰이 잘 못 읽었다.
/// 여기서는 칸 하나를 화면 물리 픽셀의 정수배로 그리고, 비트맵 DPI 를 화면에 맞춰 WPF 가 1:1 로 표시하게 한다.
/// </summary>
public static class PairingQr
{
    /// <summary>QR 이 차지할 수 있는 가장 큰 변(DIP). 창 폭과 함께 정한 값이다.</summary>
    public const double MaxSideDip = 360;

    /// <summary>
    /// 낮은 작업 영역에서 줄일 수 있는 가장 작은 변(DIP, #253). 가장 촘촘한 오퍼(117칸)를 150% 화면에 그려도 칸당 3px 이 남는다 —
    /// 이보다 줄이면 휴대폰이 못 읽는 크기로 돌아가므로, 그때는 줄이지 않고 스크롤로 본다.
    /// </summary>
    public const double MinSideDip = 240;

    /// <summary>
    /// Input : 여백 포함 칸 수, 최대 변(DIP), 화면 배율(물리 픽셀/DIP)
    /// Output: 칸 하나의 물리 픽셀 수(1 이상의 정수)
    /// </summary>
    public static int PixelsPerModule(int modules, double maxSideDip, double pixelsPerDip) =>
        Math.Max(1, (int)Math.Floor(maxSideDip * pixelsPerDip / modules));

    /// <summary>
    /// Input : QR 에 넣을 문자열, 화면 배율(<see cref="VisualTreeHelper.GetDpi"/> 의 PixelsPerDip), 최대 변(DIP)
    /// Output: 얼린 비트맵. DPI 가 96×배율이라 Stretch=None 으로 두면 물리 픽셀 1:1 로 그려진다.
    /// 핵심 로직: 오류 정정은 L(화면 표시용이라 훼손이 없다 — Homebase M-20). 여백 4칸은 QRCoder 행렬에 이미 들어 있다.
    /// </summary>
    public static BitmapSource Render(string text, double pixelsPerDip, double maxSideDip = MaxSideDip)
    {
        if (pixelsPerDip <= 0) pixelsPerDip = 1;
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.L);
        var matrix = data.ModuleMatrix;
        var modules = matrix.Count;
        var ppm = PixelsPerModule(modules, maxSideDip, pixelsPerDip);
        var side = modules * ppm;

        var pixels = new byte[side * side];
        for (var row = 0; row < modules; row++)
        {
            var line = matrix[row];
            for (var y = row * ppm; y < (row + 1) * ppm; y++)
            {
                var offset = y * side;
                for (var col = 0; col < modules; col++)
                {
                    var value = line[col] ? (byte)0 : (byte)255;
                    Array.Fill(pixels, value, offset + col * ppm, ppm);
                }
            }
        }

        var dpi = 96 * pixelsPerDip;
        var bitmap = BitmapSource.Create(side, side, dpi, dpi, PixelFormats.Gray8, null, pixels, side);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>
    /// Input : 지금 QR 변(DIP), QR(과 그 아래 남은 시간 줄)이 보이는 영역 아래로 넘친 높이(DIP)
    /// Output: 새 QR 변 — 넘친 만큼 줄이되 <see cref="MinSideDip"/>~<see cref="MaxSideDip"/> 사이(#253)
    /// 핵심 로직: 1366×768·150% 처럼 작업 영역이 낮으면 창이 작업 영역 높이에서 멈추고 나머지는 스크롤이라, QR 아래쪽이 스크롤 밖으로
    ///           밀려 휴대폰 카메라에 한 번에 안 잡혔다. 경로·기기 목록은 스크롤로 봐도 되지만 QR 은 한 화면에 있어야 한다.
    /// </summary>
    public static double FitSide(double currentSideDip, double overflowDip) =>
        Math.Clamp(currentSideDip - Math.Max(0, overflowDip), MinSideDip, MaxSideDip);
}
