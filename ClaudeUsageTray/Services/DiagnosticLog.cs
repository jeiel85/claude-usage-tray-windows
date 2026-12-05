using System.IO;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 화면에 다 보이지 않는 실패·형식 변화를 남기는 진단 로그(<c>%TEMP%\claude_usage_tray_diagnostics.log</c>).
/// 공유 폴더 동기화 실패(#113), OpenCode DB 형식 변화(#115), 모르는 Antigravity 창(#141), Claude·Console 응답 형식 변화(#353·#356·#361)처럼
/// "줄이 조용히 사라지는" 경우의 원인을 사용자·개발자가 나중에 찾을 수 있게 한다. 쓰기는 업데이트 진단 로그와 같은 함수
/// (<see cref="UpdateService.AppendDebugLog"/>: 시각·크기 제한·잠금)를 쓴다. 로그는 진단 보조라 쓰기 실패는 무시된다.
/// 토큰·쿠키·API 키 같은 비밀은 넣지 않는다 — 부르는 쪽은 형식 이름·상태 코드·예외 메시지만 넘긴다.
/// </summary>
public static class DiagnosticLog
{
    internal static readonly string LogPath = Path.Combine(Path.GetTempPath(), "claude_usage_tray_diagnostics.log");
    private const long MaxBytes = 512 * 1024;

    /// <summary>같은 키는 실행 중 한 번만 쓴다. 키가 끝없이 늘지 않게 상한을 넘으면 비운다(다시 한 번씩 쓰일 뿐이다).</summary>
    private const int MaxKeys = 512;
    private static readonly HashSet<string> Written = new(StringComparer.Ordinal);

    /// <summary>
    /// <paramref name="key"/> 로 처음 부를 때만 한 줄 쓴다 — 2분마다 같은 실패가 반복돼도 로그가 그 줄로 차지 않게.
    /// 이번에 썼으면 true.
    /// </summary>
    public static bool Once(string key, string line)
    {
        lock (Written)
        {
            if (Written.Count >= MaxKeys) Written.Clear();
            if (!Written.Add(key)) return false;
        }
        UpdateService.AppendDebugLog(LogPath, line, MaxBytes);
        return true;
    }
}
