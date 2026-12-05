using System.Globalization;
using System.Text.RegularExpressions;

namespace ClaudeUsageTray.Services;

/// <summary>
/// Claude Code 가 트랜스크립트에 남기는 사용 제한 문구에서 풀리는 시각을 읽는다(#265). 알림 본문에 "15:00 초기화 · 3h 남음" 을
/// 적기 위한 것이라, 못 읽으면 null 을 돌려 호출부가 예전 문구("잠시 뒤 다시 시도")로 물러난다 — 시각을 지어내지 않는다.
/// <list type="bullet">
/// <item><c>Claude AI usage limit reached|1748563200</c> — 옛 형식, 파이프 뒤 유닉스 초</item>
/// <item><c>… resets 3pm</c>·<c>resets 3:30pm</c>·<c>resets 15:00</c> — 시각만(그 기록 뒤 처음 오는 그 시각)</item>
/// <item><c>… resets Oct 9, 5pm</c>·<c>resets Oct 9 at 5pm</c> — 날짜와 시각</item>
/// <item>끝에 <c>(Asia/Seoul)</c> 처럼 시간대가 붙으면 그 시간대로, 없거나 모르는 시간대면 이 PC 시간대로 읽는다</item>
/// </list>
/// </summary>
internal static class RateLimitResetParser
{
    private static readonly Regex UnixSuffix = new(@"\|\s*(?<ts>\d{9,11})\s*$", RegexOptions.CultureInvariant);

    private static readonly Regex Resets = new(
        @"\bresets?\s+(?:at\s+)?" +
        @"(?:(?<month>[A-Za-z]{3,9})\.?\s+(?<day>\d{1,2})(?:st|nd|rd|th)?,?\s+(?:at\s+)?)?" +
        @"(?<hour>\d{1,2})(?::(?<minute>\d{2}))?\s*(?<ampm>[ap]\.?m\.?)?" +
        @"(?:\s*\((?<tz>[^)]+)\))?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <param name="text">rate_limit 기록의 문구</param>
    /// <param name="eventAt">그 기록의 시각 — 날짜 없는 "3pm" 은 이 뒤 처음 오는 3시다</param>
    public static DateTimeOffset? TryParse(string? text, DateTimeOffset eventAt)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var unix = UnixSuffix.Match(text);
        if (unix.Success && long.TryParse(unix.Groups["ts"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            try { return DateTimeOffset.FromUnixTimeSeconds(seconds); }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        var m = Resets.Match(text);
        if (!m.Success) return null;

        var hour = int.Parse(m.Groups["hour"].Value, CultureInfo.InvariantCulture);
        var minute = m.Groups["minute"].Success ? int.Parse(m.Groups["minute"].Value, CultureInfo.InvariantCulture) : 0;
        if (m.Groups["ampm"].Success)
        {
            if (hour is < 1 or > 12) return null;
            var pm = char.ToLowerInvariant(m.Groups["ampm"].Value[0]) == 'p';
            hour = hour % 12 + (pm ? 12 : 0);
        }
        else if (!m.Groups["minute"].Success)
        {
            return null; // "resets 3" 처럼 오전·오후도 분도 없으면 시각인지 알 수 없다
        }
        if (hour > 23 || minute > 59) return null;

        var zone = FindZone(m.Groups["tz"].Success ? m.Groups["tz"].Value.Trim() : null);
        var eventInZone = TimeZoneInfo.ConvertTime(eventAt, zone);

        DateTime candidate;
        if (m.Groups["month"].Success)
        {
            if (!TryMonth(m.Groups["month"].Value, out var month)) return null;
            var day = int.Parse(m.Groups["day"].Value, CultureInfo.InvariantCulture);
            if (day < 1 || day > DateTime.DaysInMonth(eventInZone.Year, month)) return null;
            candidate = new DateTime(eventInZone.Year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
            // 연말에 "Jan 2" 처럼 해를 넘긴 날짜
            if (candidate < eventInZone.DateTime.AddDays(-1)) candidate = candidate.AddYears(1);
        }
        else
        {
            candidate = eventInZone.Date.AddHours(hour).AddMinutes(minute);
            if (candidate <= eventInZone.DateTime) candidate = candidate.AddDays(1);
        }

        return new DateTimeOffset(candidate, zone.GetUtcOffset(candidate));
    }

    private static TimeZoneInfo FindZone(string? id)
    {
        if (string.IsNullOrEmpty(id)) return TimeZoneInfo.Local;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { return TimeZoneInfo.Local; }
    }

    private static bool TryMonth(string name, out int month)
    {
        var key = name.Length >= 3 ? name[..3].ToLowerInvariant() : name.ToLowerInvariant();
        month = key switch
        {
            "jan" => 1, "feb" => 2, "mar" => 3, "apr" => 4, "may" => 5, "jun" => 6,
            "jul" => 7, "aug" => 8, "sep" => 9, "oct" => 10, "nov" => 11, "dec" => 12,
            _ => 0,
        };
        return month != 0;
    }
}
