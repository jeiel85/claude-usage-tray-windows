using System.Text.Json;
using ClaudeUsageTray.Models;
using Xunit;

namespace ClaudeUsageTray.Tests.Models;

/// <summary>
/// #86: Claude 사용량 응답의 필드 하나가 형식을 바꿔도(null·문자열·숫자↔문자열) Deserialize 전체가 JsonException 으로 실패해
/// 5시간·7일 게이지까지 함께 사라지지 않는다. 읽을 수 없는 필드만 "없을 때" 와 같은 값이 된다.
/// UsageApiService 와 같은 옵션으로 읽는다.
/// </summary>
public class UsageResponseLenientParsingTests
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private static UsageResponse Parse(string json) => JsonSerializer.Deserialize<UsageResponse>(json, Options)!;

    [Fact]
    public void WrongTypedFields_DoNotDropTheOtherWindows()
    {
        var usage = Parse("""
            {"five_hour":{"utilization":null,"resets_at":1764219600},
             "seven_day":{"utilization":"42.5","resets_at":"2026-12-01T00:00:00Z"},
             "seven_day_opus":{"utilization":{"value":3},"resets_at":null},
             "extra_usage":{"is_enabled":null,"monthly_limit":"2300","used_credits":[1],"utilization":true,"currency":7,
                            "decimal_places":"2","disabled_reason":{"code":"x"},"user_disabled":"no","spend_limit_reached":0,
                            "credits_ever_enabled":"true"}}
            """);

        Assert.NotNull(usage.FiveHour);
        Assert.Equal(0, usage.FiveHour!.Utilization);
        Assert.Null(usage.FiveHour.ResetsAt);

        Assert.NotNull(usage.SevenDay);
        Assert.Equal(42.5, usage.SevenDay!.Utilization);
        Assert.Equal("2026-12-01T00:00:00Z", usage.SevenDay.ResetsAt);

        Assert.Equal(0, usage.SevenDayOpus!.Utilization);

        var extra = usage.ExtraUsage!;
        Assert.False(extra.IsEnabled);
        Assert.Equal(2300, extra.MonthlyLimit);
        Assert.Null(extra.UsedCredits);
        Assert.Null(extra.Utilization);
        Assert.Null(extra.Currency);
        Assert.Equal(2, extra.DecimalPlaces);
        Assert.Null(extra.DisabledReason);
        Assert.False(extra.UserDisabled);
        Assert.False(extra.SpendLimitReached);
        Assert.False(extra.CreditsEverEnabled);
    }

    // 정상 응답(2026-11-27 실측 모양)은 예전과 똑같이 읽힌다 — 받지 않은 필드(daily 등)도 그대로 ExtensionData 에 남는다.
    [Fact]
    public void CurrentShape_ReadsAsBefore()
    {
        var usage = Parse("""
            {"five_hour":{"utilization":10,"resets_at":"2026-11-27T05:00:00Z"},
             "seven_day":null,
             "extra_usage":{"is_enabled":true,"monthly_limit":2300,"used_credits":120.0,"utilization":5.2,"currency":"USD","decimal_places":2,
                            "disabled_reason":null,"user_disabled":false,"spend_limit_reached":true,"credits_ever_enabled":true,"daily":null}}
            """);

        Assert.Equal(10, usage.FiveHour!.Utilization);
        Assert.Equal("2026-11-27T05:00:00Z", usage.FiveHour.ResetsAt);
        Assert.Null(usage.SevenDay);

        var extra = usage.ExtraUsage!;
        Assert.True(extra.IsEnabled);
        Assert.Equal(2300, extra.MonthlyLimit);
        Assert.Equal(120.0, extra.UsedCredits);
        Assert.Equal(5.2, extra.Utilization);
        Assert.Equal("USD", extra.Currency);
        Assert.Equal(2, extra.DecimalPlaces);
        Assert.Null(extra.DisabledReason);
        Assert.True(extra.SpendLimitReached);
        Assert.True(extra.CreditsEverEnabled);
        Assert.True(extra.ExtensionData!.ContainsKey("daily"));
    }
}
