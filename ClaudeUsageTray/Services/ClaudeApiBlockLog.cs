namespace ClaudeUsageTray.Services;

/// <summary>
/// Claude 사용량 API 가 429·403 으로 막힌 때와 풀린 때를 진단 로그에 한 줄씩 남긴다(#375). 쿨다운 동안 화면에는 안내 한 줄뿐이라,
/// 언제·왜 막혔는지는 API 를 직접 불러 봐야 알 수 있었다. 같은 이유로 이어지는 동안은 다시 쓰지 않는다.
/// 상태 코드와 오류 종류만 남긴다(응답 본문은 남기지 않는다).
/// </summary>
internal sealed class ClaudeApiBlockLog(Action<string> write)
{
    private string? _reason;
    private DateTimeOffset _since;

    /// <summary>
    /// Input : API 를 실제로 부른 뒤의 마지막 오류(성공이면 null), 서버가 막아 쉬어야 할 초(막힘이 아니면 0), 지금 시각
    /// Output: 없음(막힘 시작·이유 바뀜·풀림일 때만 한 줄)
    /// 핵심 로직: 막힌 뒤의 네트워크 오류·401 은 풀렸다는 뜻이 아니므로 그대로 둔다 — 성공했을 때만 풀린 것으로 적는다.
    /// </summary>
    public void Observe(string? lastError, int retryAfterSeconds, DateTimeOffset now)
    {
        if (lastError is null)
        {
            if (_reason is null) return;
            write($"Claude API: 다시 조회됨 — {_reason}, {_since.ToLocalTime():yyyy-MM-dd HH:mm} 부터 {(int)(now - _since).TotalMinutes}분 막힘 (#375).");
            _reason = null;
            return;
        }

        if (retryAfterSeconds <= 0) return;
        var reason = Describe(lastError);
        if (reason == _reason) return;
        if (_reason is null) _since = now;
        _reason = reason;
        write($"Claude API: 막힘 — {reason}, {now.AddSeconds(retryAfterSeconds).ToLocalTime():HH:mm} 에 다시 조회 (#375).");
    }

    private static string Describe(string lastError)
    {
        if (!lastError.StartsWith("HTTP 403", StringComparison.Ordinal)) return "HTTP 429";
        return UsageApiService.IsOAuthNotAllowed(lastError)
            ? "HTTP 403 permission_error (currently not allowed)"
            : "HTTP 403 permission_error";
    }
}
