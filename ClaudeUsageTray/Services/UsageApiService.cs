using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public class UsageApiService
{
    /// <summary>
    /// Sentinel <see cref="LastError"/> value set when no OAuth access token could be resolved
    /// (i.e. before any network call). ViewModels compare against this to surface an actionable
    /// login hint instead of the raw string. Non-localized on purpose — it's an internal marker.
    /// </summary>
    public const string NoTokenError = "No access token found";

    private const string UsageEndpoint = "https://api.anthropic.com/api/oauth/usage";
    private static readonly HttpClient SharedHttp = new() { Timeout = TimeSpan.FromSeconds(AppConstants.ApiTimeoutSeconds) };
    private readonly HttpClient _http;
    private readonly Func<Task<string?>> _tokenProvider;
    private readonly Func<DateTimeOffset> _clock;

    // 401·5xx 가 이어질 때의 쉬는 간격(#99). 첫 실패는 평소 주기(2분)대로 다시 묻고, 이어지면 4·8·16·30분.
    private static readonly TimeSpan[] FailureBackoffSteps =
        [TimeSpan.Zero, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(8), TimeSpan.FromMinutes(16), TimeSpan.FromMinutes(30)];
    private int _consecutiveFailures;
    private DateTimeOffset _failureRetryAt = DateTimeOffset.MinValue;
    private string? _failedToken;
    // "currently not allowed" 403 이 이어진 횟수와 그 토큰(#375) — 간격만 늘리고, 쉬는 것은 호출부가 LastRetryAfterSeconds 로 한다.
    private int _consecutiveNotAllowed;
    private string? _notAllowedToken;

    public string? LastRawResponse { get; private set; }
    public string? LastError { get; private set; }
    /// <summary>
    /// 마지막 요청이 429·403 으로 막혔을 때 쉬어야 할 초. 그 밖의 결과(성공·다른 오류)면 0 — 호출부는 0 보다 크면 쿨다운을 새로
    /// 건다. 성공 뒤에도 남아 있으면 성공할 때마다 같은 쿨다운이 다시 걸린다(#375).
    /// </summary>
    public int LastRetryAfterSeconds { get; private set; } = 0;

    public UsageApiService(CredentialService credentials)
        : this(credentials.GetValidAccessTokenAsync, SharedHttp)
    {
    }

    internal UsageApiService(Func<Task<string?>> tokenProvider, HttpClient http, Func<DateTimeOffset>? clock = null)
    {
        _tokenProvider = tokenProvider;
        _http = http;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    /// <summary>
    /// 401·5xx 뒤 다시 묻지 않고 기다리는 중이면 그 시각(UTC), 아니면 null.
    /// 429·403 의 쿨다운(<see cref="LastRetryAfterSeconds"/>)과 달리 화면에 "잠시 제한" 안내를 띄울 일이 아니라 따로 둔다.
    /// </summary>
    public DateTimeOffset? FailureRetryAtUtc => _clock() < _failureRetryAt ? _failureRetryAt : null;

    public async Task<UsageResponse?> FetchUsageAsync()
    {
        LastRetryAfterSeconds = 0;
        var token = await _tokenProvider();
        // 빈 문자열도 "토큰 없음"이다 — 그대로 보내면 인증 없는 요청이 되어 429 로 돌아오고,
        // 호출부가 이를 일시적 rate limit 으로 오진한다.
        if (string.IsNullOrWhiteSpace(token))
        {
            LastError = NoTokenError;
            return null;
        }

        // 같은 토큰으로 401·5xx 가 이어지는 동안은 요청을 보내지 않고 지난 결과(LastError)를 그대로 둔다(#99).
        // 토큰이 바뀌면(Claude Code 가 갱신·재로그인) 기다리지 않는다 — 실패 원인이 그 토큰이었을 수 있다.
        if (token == _failedToken && _clock() < _failureRetryAt)
        {
            return null;
        }

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, UsageEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("anthropic-beta", "oauth-2025-04-20");

            var response = await _http.SendAsync(request);
            LastRawResponse = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                int statusCode = (int)response.StatusCode;
                if (statusCode == 429)
                {
                    // Retry-After 헤더가 없거나 파싱 실패해도 기본 backoff(300s)을 보장 — UI가 항상 쿨다운 분기로 라우팅되도록
                    if (response.Headers.TryGetValues("Retry-After", out var vals) &&
                        int.TryParse(vals.FirstOrDefault(), out var ra) && ra > 0)
                    {
                        LastRetryAfterSeconds = ra;
                    }
                    else
                    {
                        LastRetryAfterSeconds = AppConstants.DefaultRateLimitBackoffSeconds;
                    }
                }
                else if (statusCode == 403 && (LastRawResponse?.Contains("permission_error") ?? false))
                {
                    // "currently not allowed" 는 결제·계정 검증처럼 풀릴 수 있는 상태라 짧게 시작해 늘린다(#375).
                    // 그 밖의 permission_error 는 토큰 스코프 문제이므로 같은 결과를 반복 두드리지 않도록 긴 backoff.
                    LastRetryAfterSeconds = IsOAuthNotAllowed(LastRawResponse)
                        ? NextNotAllowedBackoffSeconds(token)
                        : AppConstants.PermissionDeniedBackoffSeconds;
                }
                else if (statusCode == 401 || statusCode >= 500)
                {
                    RecordFailure(token);
                }
                LastError = $"HTTP {statusCode}: {LastRawResponse}";
                return null;
            }

            ResetFailureBackoff();
            LastError = null;
            var usage = JsonSerializer.Deserialize<UsageResponse>(LastRawResponse,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            // 응답 모양이 바뀌어 줄·시간선이 조용히 사라지는 경우를 진단 로그에 한 번 남긴다(#353, #361).
            foreach (var (key, message) in ClaudeUsageShape.Describe(usage))
                DiagnosticLog.Once(key, message);
            return usage;
        }
        catch (Exception ex)
        {
            // 네트워크 오류·시간 초과는 쉬지 않는다 — 연결이 돌아오면 바로 다시 보여야 한다.
            LastError = ex.Message;
            return null;
        }
    }

    /// <summary>403 본문이 "currently not allowed"(구독 결제 실패·신규 계정 검증)인가 — 영구적인 권한 부족과 가른다.</summary>
    internal static bool IsOAuthNotAllowed(string? error) =>
        error?.Contains("currently not allowed", StringComparison.Ordinal) == true;

    private int NextNotAllowedBackoffSeconds(string token)
    {
        if (token != _notAllowedToken) _consecutiveNotAllowed = 0;
        _notAllowedToken = token;
        var steps = AppConstants.OAuthNotAllowedBackoffSeconds;
        return steps[Math.Min(_consecutiveNotAllowed++, steps.Length - 1)];
    }

    /// <summary>401·5xx 가 이어진 횟수만큼 다음 요청을 미룬다. 429·403 은 서버가 정한 쿨다운을 따로 쓴다.</summary>
    private void RecordFailure(string token)
    {
        if (token != _failedToken) _consecutiveFailures = 0;
        _failedToken = token;
        _consecutiveFailures++;
        var step = FailureBackoffSteps[Math.Min(_consecutiveFailures - 1, FailureBackoffSteps.Length - 1)];
        _failureRetryAt = _clock() + step;
    }

    /// <summary>
    /// 실패 백오프를 푼다. 성공했을 때와, 자격 파일이 바뀌었을 때(계정 전환·재로그인 — 같은 토큰을 다시 쓰더라도
    /// 사용자가 손을 쓴 직후라 바로 확인해야 한다) 부른다.
    /// </summary>
    public void ResetFailureBackoff()
    {
        _consecutiveFailures = 0;
        _failureRetryAt = DateTimeOffset.MinValue;
        _failedToken = null;
        _consecutiveNotAllowed = 0;
        _notAllowedToken = null;
    }
}
