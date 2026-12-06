using ClaudeUsageTray.Services;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// 레이트 리밋 기록 문구에서 풀리는 시각을 읽는다(#265). 못 읽는 문구는 null — 알림은 예전 문구로 물러난다.
/// </summary>
[Collection("WpfTests")] // AlertText 는 Loc 문구를 비교한다
public class RateLimitResetParserTests
{
    private static readonly TimeZoneInfo Seoul = TimeZoneInfo.FindSystemTimeZoneById("Asia/Seoul");

    // 기록 시각: 서울 2026-12-06 13:20
    private static readonly DateTimeOffset EventAt = new(2026, 12, 6, 13, 20, 0, TimeSpan.FromHours(9));

    [Theory]
    [InlineData("You've hit your limit · resets 3pm (Asia/Seoul)", 2026, 12, 6, 15, 0)]
    [InlineData("5-hour limit reached ∙ resets 3:30pm (Asia/Seoul)", 2026, 12, 6, 15, 30)]
    [InlineData("limit reached · resets 11am (Asia/Seoul)", 2026, 12, 7, 11, 0)]   // 이미 지난 시각이면 다음 날
    [InlineData("limit reached · resets 12am (Asia/Seoul)", 2026, 12, 7, 0, 0)]    // 자정
    [InlineData("limit reached · resets 12pm (Asia/Seoul)", 2026, 12, 7, 12, 0)]   // 정오(이미 지남)
    [InlineData("Weekly limit reached ∙ resets Dec 9, 5pm (Asia/Seoul)", 2026, 12, 9, 17, 0)]
    [InlineData("Weekly limit reached ∙ resets Dec 9 at 5pm (Asia/Seoul)", 2026, 12, 9, 17, 0)]
    [InlineData("Weekly limit reached ∙ resets Jan 2, 9am (Asia/Seoul)", 2027, 1, 2, 9, 0)] // 해를 넘김
    [InlineData("limit reached · resets 18:45 (Asia/Seoul)", 2026, 12, 6, 18, 45)]
    public void ReadsTheResetTime_InTheNamedZone(string text, int y, int mo, int d, int h, int mi)
    {
        var expected = new DateTimeOffset(new DateTime(y, mo, d, h, mi, 0), Seoul.GetUtcOffset(new DateTime(y, mo, d, h, mi, 0)));
        Assert.Equal(expected, RateLimitResetParser.TryParse(text, EventAt));
    }

    [Fact]
    public void ReadsTheOldPipeFormat_AsUnixSeconds()
    {
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1765000000),
            RateLimitResetParser.TryParse("Claude AI usage limit reached|1765000000", EventAt));
    }

    [Fact]
    public void WithoutAZone_UsesThisPcsZone()
    {
        var local = TimeZoneInfo.ConvertTime(EventAt, TimeZoneInfo.Local);
        var expectedLocal = local.Date.AddHours(23).AddMinutes(30);
        if (expectedLocal <= local.DateTime) expectedLocal = expectedLocal.AddDays(1);

        var parsed = RateLimitResetParser.TryParse("You've hit your limit - resets 11:30pm", EventAt);

        Assert.Equal(new DateTimeOffset(expectedLocal, TimeZoneInfo.Local.GetUtcOffset(expectedLocal)), parsed);
    }

    [Fact]
    public void UnknownZone_FallsBackToThisPcsZone() =>
        Assert.Equal(
            RateLimitResetParser.TryParse("resets 11:30pm", EventAt),
            RateLimitResetParser.TryParse("resets 11:30pm (Not/AZone)", EventAt));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Claude Code hit a usage limit")]       // 시각 없음
    [InlineData("resets soon")]
    [InlineData("resets 3")]                            // 오전·오후도 분도 없음
    [InlineData("resets 13pm")]
    [InlineData("resets 25:00")]
    [InlineData("resets Foo 9, 5pm")]                   // 모르는 달
    [InlineData("resets Feb 30, 5pm")]                  // 없는 날
    public void UnreadableText_IsNull(string? text) =>
        Assert.Null(RateLimitResetParser.TryParse(text, EventAt));

    [Fact]
    public void AlertBody_NamesTheResetTime_OrFallsBack()
    {
        var now = new DateTimeOffset(2026, 12, 6, 13, 20, 0, TimeSpan.Zero);

        Assert.Equal(Loc.RateLimitAlertBody, AlertText.RateLimitBody(null, now));
        Assert.Equal(Loc.RateLimitAlertBody, AlertText.RateLimitBody(now.AddMinutes(-1), now)); // 이미 풀림
        var body = AlertText.RateLimitBody(now.AddHours(2), now);
        Assert.Equal(Loc.RateLimitAlertBodyWithReset(AlertText.ResetText(now.AddHours(2), now)!), body);
        Assert.Contains("2h 0m", body);
    }
}
