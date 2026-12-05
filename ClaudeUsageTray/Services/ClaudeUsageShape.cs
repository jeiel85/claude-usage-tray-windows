using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

/// <summary>
/// Claude 사용량 응답의 모양 변화 감지(#353, #361). 문서화되지 않은 응답이라 서버가 <c>extra_usage</c> 를 빼고
/// <c>spend</c> 블록만 보내거나 기간 필드를 더하면 줄·시간선이 아무 신호 없이 사라지거나 빠진 채로 남는다.
/// 지금 읽는 방식은 바꾸지 않고(모양을 모르는 값을 추측해 그리지 않는다) 진단 로그에 한 번 남길 줄만 고른다.
/// </summary>
public static class ClaudeUsageShape
{
    /// <summary>
    /// <see cref="ExtraUsage"/> 가 속성으로 받지 않지만 이미 알고 있는 <c>extra_usage</c> 필드(2026-11-27 실측).
    /// <c>daily</c>·<c>weekly</c> 는 지금 늘 null — 값이 오기 시작하면 기간 정보일 수 있어 보고한다.
    /// </summary>
    private static readonly HashSet<string> KnownUnmappedExtraFields = new(StringComparer.Ordinal) { "credits_can_pay" };
    private static readonly HashSet<string> KnownNullExtraFields = new(StringComparer.Ordinal) { "daily", "weekly" };

    private static readonly string[] PeriodHints = ["reset", "period", "window", "cycle", "start", "end", "daily", "weekly", "monthly"];

    /// <summary>진단 로그에 남길 (키, 문구). 키는 같은 변화가 실행 중 한 번만 쓰이게 하는 데 쓴다. 변화가 없으면 비어 있다.</summary>
    public static IReadOnlyList<(string Key, string Message)> Describe(UsageResponse? usage)
    {
        var lines = new List<(string, string)>();
        if (usage is null) return lines;

        var spendKeys = usage.Spend.ValueKind == JsonValueKind.Object
            ? usage.Spend.EnumerateObject().Select(p => p.Name).ToArray()
            : [];

        if (usage.ExtraUsage is null && usage.Spend.ValueKind == JsonValueKind.Object)
        {
            // 추가 사용 줄은 extra_usage 로만 그린다 — spend 만 오면 줄이 숨는다. spend 전체 모양 실측 샘플이 없어 폴백 파서는 두지 않았다.
            lines.Add(("claude-shape:extra-missing",
                $"Claude usage: extra_usage 없음, spend 블록만 옴(키: {string.Join(",", spendKeys)}) — 추가 사용 줄이 숨겨진다(#353)."));
        }

        foreach (var name in spendKeys)
        {
            if (LooksLikePeriod(name))
                lines.Add(($"claude-shape:spend-period:{name}",
                    $"Claude usage: spend 에 기간으로 보이는 필드 '{name}' — 추가 사용 막대 시간선 검토(#361)."));
        }

        if (usage.ExtraUsage?.ExtensionData is { } extra)
        {
            foreach (var (name, value) in extra)
            {
                if (KnownUnmappedExtraFields.Contains(name)) continue;
                if (KnownNullExtraFields.Contains(name) && value.ValueKind == JsonValueKind.Null) continue;

                var hint = LooksLikePeriod(name) ? " — 기간 필드일 수 있음, 추가 사용 막대 시간선 검토(#361)" : "";
                lines.Add(($"claude-shape:extra-field:{name}",
                    $"Claude usage: extra_usage 새 필드/값 '{name}' ({value.ValueKind}){hint}."));
            }
        }

        return lines;
    }

    private static bool LooksLikePeriod(string name) =>
        PeriodHints.Any(h => name.Contains(h, StringComparison.OrdinalIgnoreCase));
}
