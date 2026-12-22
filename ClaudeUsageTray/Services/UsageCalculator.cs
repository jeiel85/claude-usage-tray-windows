using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public static class UsageCalculator
{
    /// <summary>
    /// 리셋 시각이 지난(끝난) 창인가 — 끝난 창의 사용률은 지금 창을 설명하지 않는다. 리셋 시각을 모르면 끝났다고 단정하지 않는다.
    /// Claude·Codex·추가 한도·캐시·동기화 폴백이 모두 이 판정 하나를 쓴다(#375): 경로마다 따로 적어 두면 하나만 빠져도
    /// 끝난 창의 % 가 남는다(#372).
    /// </summary>
    public static bool IsWindowEnded(DateTimeOffset? resetAt, DateTimeOffset now) => resetAt is { } reset && reset <= now;

    public static string CalcDepletionLabel(UsageWindow w, DateTimeOffset now)
    {
        if (w.ResetsAtParsed is null || w.UsagePercent <= 0.02 || w.UsagePercent >= 1.0) return "";

        var windowStart = w.ResetsAtParsed.Value - TimeSpan.FromHours(5);
        var elapsed = now - windowStart;
        if (elapsed.TotalMinutes < 5) return "";

        double ratePerHour = w.UsagePercent / elapsed.TotalHours;
        if (ratePerHour <= 0) return "";

        double hoursToFull = (1.0 - w.UsagePercent) / ratePerHour;
        var remaining = w.ResetsAtParsed.Value - now;

        if (hoursToFull >= remaining.TotalHours) return "";

        var depletionAt = now.AddHours(hoursToFull).ToLocalTime();
        return Loc.DepletionAt(depletionAt.ToString("HH:mm"));
    }

    public static string CalcLongDepletionLabel(UsageWindow w, DateTimeOffset now)
    {
        if (w.ResetsAtParsed is null || w.UsagePercent <= 0.02 || w.UsagePercent >= 1.0) return "";

        var windowStart = w.ResetsAtParsed.Value - TimeSpan.FromDays(7);
        var elapsed = now - windowStart;
        if (elapsed.TotalHours < 2) return "";

        double ratePerDay = w.UsagePercent / elapsed.TotalDays;
        if (ratePerDay <= 0) return "";

        double daysToFull = (1.0 - w.UsagePercent) / ratePerDay;
        var remaining = w.ResetsAtParsed.Value - now;

        if (daysToFull >= remaining.TotalDays) return "";

        var depletionAt = now.AddDays(daysToFull).ToLocalTime();
        var timeStr = daysToFull < 1
            ? depletionAt.ToString("HH:mm")
            : depletionAt.ToString("M/d HH:mm");
        return Loc.DepletionAt(timeStr);
    }

    public static string CalcCostLabel(long input, long output, long cacheRead, long cacheWrite)
    {
        var cost = input * 3e-6
                 + output * 15e-6
                 + cacheRead * 0.3e-6
                 + cacheWrite * 3.75e-6;
        if (cost < 0.001) return "";
        return Loc.CostEstimate(cost);
    }

    public static string FormatResetLabel(DateTimeOffset? resetAt, bool isEstimated, bool showAbsolute, DateTimeOffset now)
    {
        if (resetAt is null) return "";
        var diff = resetAt.Value - now;
        if (diff.TotalSeconds <= 0) return "";
        var time = FormatRemaining(diff);
        var rel = isEstimated ? Loc.ResetsInEstimated(time) : Loc.ResetsIn(time);
        // 팝업 폭이 모자라 줄바꿈될 때 "(11-21" / "22:04)" 처럼 시각이 둘로 갈리지 않게,
        // 괄호 안 날짜·시각 사이는 줄바꿈 없는 공백으로 묶는다(#234). 줄은 "(" 앞에서 넘어간다.
        return showAbsolute ? $"{rel} ({FormatClockStamp(resetAt.Value, now).Replace(' ', ' ')})" : rel;
    }

    /// <summary>남은 시간 "9m 05s"·"42m"·"3h 12m"·"2d 4h" — 초기화 라벨과 같은 표기.</summary>
    public static string FormatRemaining(TimeSpan diff)
    {
        if (diff.TotalMinutes < 10) return $"{(int)diff.TotalMinutes}m {diff.Seconds:D2}s";
        if (diff.TotalHours < 1) return $"{(int)diff.TotalMinutes}m";
        if (diff.TotalDays < 1) return $"{(int)diff.TotalHours}h {diff.Minutes}m";
        return $"{(int)diff.TotalDays}d {diff.Hours}h";
    }

    /// <summary>절대 시각 표기 — 오늘이면 "HH:mm", 아니면 "MM/dd HH:mm".</summary>
    public static string FormatClockStamp(DateTimeOffset at, DateTimeOffset now)
    {
        var local = at.ToLocalTime();
        return local.Date == now.LocalDateTime.Date
            ? local.ToString("HH:mm")
            : local.ToString("MM/dd HH:mm");
    }

    /// <summary>
    /// 동기화 스냅샷의 관측 시각 표기. 오늘 관측이면 시각만, 아니면 날짜를 붙인다 —
    /// 최후 폴백은 최대 24시간 전 관측까지 쓰므로, 시각만 적으면 어제 값이 방금 값처럼 읽힌다.
    /// 날짜 형식은 <see cref="FormatResetLabel"/> 의 절대 시각 표기와 맞춘다.
    /// 두 시각은 각자 시스템 시간대로 변환한다 — 지금의 오프셋을 관측 시각에 그대로 적용하면
    /// 24시간 안에 서머타임 전환이 끼었을 때 관측 시각이 1시간 어긋난다.
    /// <paramref name="zone"/> 은 테스트용이며 생략하면 시스템 시간대다.
    /// </summary>
    public static string FormatObservedAt(DateTimeOffset observedAt, DateTimeOffset now, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        var local = TimeZoneInfo.ConvertTime(observedAt, zone);
        return local.Date == TimeZoneInfo.ConvertTime(now, zone).Date
            ? local.ToString("HH:mm")
            : local.ToString("MM/dd HH:mm");
    }

    /// <summary>
    /// 리셋 시각과 창 길이로 "시간 진행률"(0~1)을 역산한다.
    /// 창 시작 = 리셋 - 창 길이 이므로, 경과 비율 = 1 - 남은시간 / 창 길이.
    /// 진행 막대 위 시간선 마커의 가로 위치가 이 값이다.
    ///
    /// 지금이 창 밖이면 <c>null</c> — 마커를 그리지 않는다는 뜻이다. 예전에는 0~1 로 잘랐는데,
    /// 그러면 "이미 끝난 창"(리셋이 과거)이 100% 경과와 구별되지 않아 마커가 오른쪽 끝에 박혔다.
    /// 창이 끝났으면 다음 창의 어디쯤인지 알 수 없으므로 위치를 지어내지 않는다.
    /// (<see cref="FormatResetLabel"/> 도 지난 리셋에는 빈 문자열을 돌려주므로 동작이 일치한다.)
    /// </summary>
    public static double? TimeProgress(DateTimeOffset? resetAt, TimeSpan window, DateTimeOffset now)
    {
        if (resetAt is null || window.TotalSeconds <= 0) return null;
        double elapsedRatio = 1.0 - (resetAt.Value - now).TotalSeconds / window.TotalSeconds;
        // elapsedRatio > 1: 리셋이 이미 지남(창 종료). < 0: 리셋이 창 길이보다 멀리 있음(창 길이가 어긋남).
        return elapsedRatio is >= 0 and <= 1 ? elapsedRatio : null;
    }

    /// <summary>
    /// 경과 시간이 최소 기준 이상이어야 페이스(빠름/여유 판정, 초과색)를 신뢰할 수 있다고 본다.
    /// 창 초반 1~2분 사용이 "거의 전부 초과"로 과장돼 보이는 것을 막는다.
    /// 진행률을 모르면(창 밖) 페이스도 판정하지 않는다.
    /// </summary>
    public static bool IsPaceSettled(double? timeProgress, TimeSpan window, TimeSpan minElapsed)
        => timeProgress is double progress && progress * window.TotalSeconds >= minElapsed.TotalSeconds;

    /// <summary>
    /// 응답의 window_minutes 를 창 길이로 변환한다. 길이를 모르면 <paramref name="fallback"/>.
    /// Codex 는 플랜/계정에 따라 창이 5시간이 아니라 주간일 수 있어, 길이를 하드코딩하면
    /// 시간 진행률이 음수로 나와 0 으로 잘리고(=시간선이 왼쪽 끝에 붙어 안 보임) 만다.
    /// </summary>
    public static TimeSpan WindowSpan(int? windowMinutes, TimeSpan fallback) =>
        windowMinutes is int m && m > 0 ? TimeSpan.FromMinutes(m) : fallback;

    public static string FormatTokenShort(long tokens) =>
        tokens >= 1_000_000 ? $"{tokens / 1_000_000.0:F1}M" :
        tokens >= 1_000     ? $"{tokens / 1_000.0:F1}K" :
        tokens.ToString();

    public static int ThresholdToPriority(int threshold) => threshold switch
    {
        >= 100 => 5,
        >= 90  => 4,
        >= 75  => 3,
        _      => 2
    };

    public static bool IsNoUsageInformational(string? message, string providerKey)
    {
        if (string.IsNullOrWhiteSpace(message)) return false;
        return providerKey switch
        {
            UsageProviderKind.Codex     => message == Loc.CodexNoUsageToday,
            UsageProviderKind.OpenCode  => message == Loc.OpenCodeNoUsageToday,
            _ => false,
        };
    }
}
