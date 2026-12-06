using System.Runtime.InteropServices;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 이 세션의 마지막 키보드·마우스 입력 뒤 지난 시간(<c>GetLastInputInfo</c>). 주기 확인이 찾은 업데이트를 자리를 비웠을 때만
/// 띄우는 데 쓴다(#89). 읽지 못하면 0 — 유휴로 보지 않는 쪽(작업 중인 화면을 가로채지 않는 쪽)으로 기운다.
/// </summary>
internal static class UserIdle
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);

    public static TimeSpan Current()
    {
        var info = new LastInputInfo { cbSize = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
        // 둘 다 부팅 뒤 밀리초(32비트, 49.7일마다 돈다) — 부호 없는 뺄셈이 한 바퀴 돈 경우도 맞게 센다.
        var idleMs = unchecked((uint)Environment.TickCount - info.dwTime);
        return TimeSpan.FromMilliseconds(idleMs);
    }
}
