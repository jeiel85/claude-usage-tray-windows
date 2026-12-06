using System.Text.Json;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// Claude 사용량 응답 모양 변화 감지(#353, #361). 서버가 extra_usage 를 빼거나 기간 필드를 더해도 지금은 아무 신호가 없었다.
/// </summary>
public class ClaudeUsageShapeTests
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private static UsageResponse Parse(string json) => JsonSerializer.Deserialize<UsageResponse>(json, Options)!;

    // 2026-11-27 실측 extra_usage(CreditDisplayTests 와 같은 값) + spend 의 알려진 부분.
    private const string CurrentShape =
        """
        {"five_hour":{"utilization":10,"resets_at":"2026-11-27T05:00:00Z"},
         "extra_usage":{"is_enabled":false,"monthly_limit":2300,"used_credits":0.0,"utilization":0.0,"currency":"USD","decimal_places":2,
                        "disabled_reason":"out_of_credits","user_disabled":false,"spend_limit_reached":false,"credits_can_pay":"no",
                        "credits_ever_enabled":true,"daily":null,"weekly":null},
         "spend":{"limit":{"amount_minor":2300,"exponent":2},"balance":null}}
        """;

    [Fact]
    public void TodaysResponseReportsNothing()
    {
        var usage = Parse(CurrentShape);

        Assert.Empty(ClaudeUsageShape.Describe(usage));
        // 읽는 값은 그대로다.
        Assert.Equal(2300, usage.ExtraUsage!.MonthlyLimit);
    }

    [Fact]
    public void SpendWithoutExtraUsageIsReported()
    {
        var usage = Parse("""{"five_hour":{"utilization":10},"spend":{"limit":{"amount_minor":2300,"exponent":2},"balance":null}}""");

        var line = Assert.Single(ClaudeUsageShape.Describe(usage));
        Assert.Equal("claude-shape:extra-missing", line.Key);
        Assert.Contains("limit", line.Message);
    }

    [Fact]
    public void PeriodLikeFieldsAreReported()
    {
        var usage = Parse("""
            {"extra_usage":{"is_enabled":true,"monthly_limit":2300,"used_credits":100,"resets_at":"2026-12-01T00:00:00Z","daily":{"limit":100}},
             "spend":{"limit":{"amount_minor":2300},"period_end":"2026-12-01T00:00:00Z"}}
            """);

        var keys = ClaudeUsageShape.Describe(usage).Select(l => l.Key).ToArray();

        Assert.Contains("claude-shape:extra-field:resets_at", keys);
        Assert.Contains("claude-shape:extra-field:daily", keys); // 늘 null 이던 필드에 값이 오기 시작함
        Assert.Contains("claude-shape:spend-period:period_end", keys);
        Assert.DoesNotContain("claude-shape:extra-missing", keys);
    }

    [Fact]
    public void NoResponseReportsNothing() => Assert.Empty(ClaudeUsageShape.Describe(null));
}
