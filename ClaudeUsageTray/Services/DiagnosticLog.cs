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
    /// 부를 때마다 한 줄 쓴다. 상태가 바뀔 때만 부르는 곳에 쓴다(<see cref="ClaudeApiBlockLog"/>) — 주기마다 되풀이되는 실패는
    /// <see cref="Once"/> 를 쓴다.
    /// </summary>
    public static void Write(string line) => UpdateService.AppendDebugLog(LogPath, line, MaxBytes);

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
        Write(line);
        return true;
    }
}

/// <summary>
/// 세션 로그·DB 를 훑다가 읽지 못해 건너뛴 줄의 수와 첫 사유(#86). 한 줄이 깨졌다고 집계 전체를 멈추지는 않지만,
/// 예전처럼 <c>catch { }</c> 로 조용히 넘기면 백엔드 형식 변화(예: <c>rate_limits.secondary = null</c>)가 줄마다 버려져도
/// 아무도 모른다. 훑는 동안 세고, 끝에 <see cref="Report"/> 로 진단 로그에 한 줄만 남긴다.
/// 사유는 예외 종류와 메시지만 담는다(줄 내용은 넣지 않는다).
/// </summary>
internal sealed class SkippedLines
{
    private const int MaxReasonLength = 200;

    public int Count { get; private set; }

    /// <summary>첫 실패의 예외 종류 이름. 진단 로그 키에 쓴다 — 메시지는 바이트 위치처럼 매번 달라 키로 쓰지 않는다.</summary>
    public string? FirstKind { get; private set; }

    public string? FirstReason { get; private set; }

    public void Add(Exception ex)
    {
        Count++;
        if (FirstKind is not null) return;
        FirstKind = ex.GetType().Name;
        var reason = $"{FirstKind}: {ex.Message}".ReplaceLineEndings(" ");
        FirstReason = reason.Length <= MaxReasonLength ? reason : reason[..MaxReasonLength] + "…";
    }

    public void Add(SkippedLines other)
    {
        if (other.Count == 0) return;
        Count += other.Count;
        if (FirstKind is not null) return;
        FirstKind = other.FirstKind;
        FirstReason = other.FirstReason;
    }

    /// <summary>
    /// 건너뛴 줄이 있으면 진단 로그에 한 줄 쓴다. 같은 출처·같은 예외 종류는 실행 중 한 번만이라(<see cref="DiagnosticLog.Once"/>)
    /// 갱신마다 같은 줄이 쌓이지 않는다. 이번에 썼으면 true.
    /// </summary>
    public bool Report(string source, string unit) =>
        Count > 0 &&
        DiagnosticLog.Once($"skipped-lines:{source}:{FirstKind}",
            $"{source}: {unit} {Count}개를 읽지 못해 건너뜀 — 첫 사유 {FirstReason} (#86).");
}
