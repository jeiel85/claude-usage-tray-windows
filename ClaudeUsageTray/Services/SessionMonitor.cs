using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

/// <summary>
/// ~/.claude/projects 아래 세션 트랜스크립트(*.jsonl)에서 "오늘" 사용량을 집계한다.
///
/// 집계는 항상 <b>오늘 총량</b>이어야 한다 — 호출자(HistoryService.RecordToday)가 결과를
/// 그날 항목에 덮어쓰기 때문에, 부분 합계를 돌려주면 그대로 히스토리가 오염된다.
/// 그래서 증분(마지막 읽은 오프셋 이후만 읽기) 방식을 쓰지 않고, 오늘 기록됐을 수 있는
/// 파일만 골라 매번 전체를 다시 읽는다. 파일 목록 필터가 mtime 기반이라 실제로 여는 파일은
/// 보통 몇 개뿐이다.
/// </summary>
public class SessionMonitor
{
    private static readonly string DefaultProjectsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude", "projects");

    /// <summary>
    /// mtime 필터의 여유분. 파일시스템 타임스탬프 정밀도·시계 오차로 자정 직후 기록이
    /// 전날 mtime 을 갖는 경우를 대비한다. 몇 개 더 여는 비용이 누락보다 싸다.
    /// </summary>
    private static readonly TimeSpan MTimeTolerance = TimeSpan.FromHours(1);

    /// <summary>세션 제목(첫 프롬프트)을 잘라 보관할 최대 길이 — 팝업 툴팁 한 줄 분량.</summary>
    private const int MaxTitleLength = 80;

    private readonly string _projectsPath;

    /// <summary>테스트용: 마지막 스캔에서 읽지 못해 건너뛴 줄 수(#86).</summary>
    internal int SkippedLinesLastScan { get; private set; }

    /// <param name="projectsPath">트랜스크립트 루트. null 이면 ~/.claude/projects (테스트용 주입점).</param>
    public SessionMonitor(string? projectsPath = null)
    {
        _projectsPath = projectsPath ?? DefaultProjectsPath;
    }

    public SessionStats ScanTodayUsage()
    {
        var stats = new SessionStats();
        var today = DateTime.Today;

        if (!Directory.Exists(_projectsPath)) return stats;

        var sessions = new Dictionary<string, SessionPart>(StringComparer.Ordinal);
        var skipped = new SkippedLines();
        var unreadableFiles = new SkippedLines();
        foreach (var file in EnumerateFilesTouchedSince(today))
        {
            try
            {
                if (ProcessFile(file, today, stats, skipped) is { } part) MergeSession(sessions, part);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 목록을 받은 뒤 지워졌거나 잠긴 파일 — 건너뛰고 다음 갱신에 다시 읽는다.
                unreadableFiles.Add(ex);
            }
        }

        // 형식 변화로 줄이 버려지는 것을 알 수 있게 진단 로그에 남긴다 — 같은 종류는 실행 중 한 번만(#86).
        SkippedLinesLastScan = skipped.Count;
        skipped.Report("Claude 세션 로그", "줄");
        unreadableFiles.Report("Claude 세션 로그", "파일");

        stats.SessionCount = sessions.Count;
        stats.Sessions.AddRange(sessions.Values.Select(p => p.Session));
        return stats;
    }

    /// <summary>파일 하나에서 읽은 세션 조각. 서브에이전트 기록이면 <see cref="IsSidechain"/>.</summary>
    private sealed record SessionPart(SessionInfo Session, bool IsSidechain);

    /// <summary>
    /// 같은 세션의 조각을 하나로 합친다(#332). Claude Code 는 서브에이전트 대화를 <c>&lt;세션&gt;/subagents/agent-*.jsonl</c>
    /// 에 따로 쓰는데 줄마다 부모의 sessionId 를 싣는다 — 파일마다 세면 세션 수가 부풀고 목록에 같은 세션이 겹쳤다.
    /// 토큰은 더하고(서브에이전트도 실제 사용량), 마지막 활동은 가장 늦은 것, 제목·폴더·브랜치는 부모 기록을 우선한다
    /// (서브에이전트의 첫 프롬프트는 사용자가 쓴 것이 아니다).
    /// </summary>
    private static void MergeSession(Dictionary<string, SessionPart> sessions, SessionPart part)
    {
        if (!sessions.TryGetValue(part.Session.SessionId, out var existing))
        {
            sessions[part.Session.SessionId] = part;
            return;
        }

        var (main, other) = existing.IsSidechain && !part.IsSidechain ? (part, existing) : (existing, part);
        var merged = main.Session;
        merged.TotalTokens = existing.Session.TotalTokens + part.Session.TotalTokens;
        if (other.Session.LastActivityUtc > merged.LastActivityUtc) merged.LastActivityUtc = other.Session.LastActivityUtc;
        if (merged.Title.Length == 0) merged.Title = other.Session.Title;
        if (merged.ProjectPath.Length == 0) merged.ProjectPath = other.Session.ProjectPath;
        if (merged.GitBranch.Length == 0) merged.GitBranch = other.Session.GitBranch;
        sessions[merged.SessionId] = main with { Session = merged, IsSidechain = existing.IsSidechain && part.IsSidechain };
    }

    /// <summary>
    /// 오늘 기록이 들어 있을 수 있는 파일만 추린다.
    /// 마지막 쓰기가 오늘 이전이면 오늘자 항목이 있을 수 없으므로 열지 않는다. 단 만든 시각도 함께 본다(#99) — Windows 는
    /// 파일을 복사·복원하면 수정 시각은 원본 것을 두고 만든 시각을 지금으로 쓴다. 다른 PC 에서 옮겨 오거나 백업에서 되살린
    /// 트랜스크립트는 수정 시각이 과거라 오늘 기록이 있어도 빠졌다. 그런 파일은 오늘 한 번 더 읽힌다(읽어도 오늘 기록이 없으면 0).
    /// 시각은 열거 결과(<see cref="DirectoryInfo.EnumerateFiles(string, SearchOption)"/> 가 디렉터리를 읽으며 함께 받은 값)에서
    /// 바로 읽는다 — 파일마다 따로 묻던(stat) 예전 방식보다 이 PC 의 2,106개 기준 104~176ms → 66~81ms(#99).
    /// </summary>
    private IEnumerable<string> EnumerateFilesTouchedSince(DateTime sinceLocalDate)
    {
        var cutoffUtc = sinceLocalDate.ToUniversalTime() - MTimeTolerance;

        IEnumerable<FileInfo> files;
        try
        {
            files = new DirectoryInfo(_projectsPath).EnumerateFiles("*.jsonl", SearchOption.AllDirectories);
        }
        catch
        {
            yield break;
        }

        foreach (var file in files)
        {
            bool touched;
            try
            {
                touched = IsTouchedSince(file.LastWriteTimeUtc, file.CreationTimeUtc, cutoffUtc);
            }
            catch
            {
                // 상태를 못 읽으면 누락보다 한 번 더 읽는 쪽을 택한다
                touched = true;
            }

            if (touched) yield return file.FullName;
        }
    }

    /// <summary>수정 시각이나 만든 시각 중 늦은 쪽이 기준 시각 이후인지(#99).</summary>
    internal static bool IsTouchedSince(DateTime lastWriteUtc, DateTime creationUtc, DateTime cutoffUtc) =>
        lastWriteUtc >= cutoffUtc || creationUtc >= cutoffUtc;

    /// <returns>오늘 활동이 있었으면 그 파일의 세션 조각, 없으면 null. 토큰 합계는 <paramref name="stats"/> 에 바로 더한다.</returns>
    private static SessionPart? ProcessFile(string filePath, DateTime sinceDate, SessionStats stats, SkippedLines skipped)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(fs);
        string? line;
        bool fileHadActivity = false;
        bool sidechain = false;
        // 트랜스크립트에 sessionId 가 없는 옛 형식이면 파일명이 곧 세션 id 다.
        var session = new SessionInfo { SessionId = Path.GetFileNameWithoutExtension(filePath) };

        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object) continue;

                // cwd·브랜치는 종류를 가리지 않고 모든 줄에 실린다. 나중 줄이 최신 상태다.
                CaptureSessionMeta(root, session);
                if (root.TryGetProperty("isSidechain", out var sideEl) && sideEl.ValueKind == JsonValueKind.True) sidechain = true;

                // 값의 종류를 먼저 본다 — GetString·GetInt64 는 종류가 다르면(null·숫자·객체) 던져, 값 하나 때문에
                // 줄 전체(토큰 합계)가 버려진다(#86). 종류가 다른 필드는 그 필드만 "없음" 이다.
                if (!TryGetNonEmptyString(root, "type", out var entryType)) continue;

                // 제목은 날짜와 무관하게 세션의 첫 사람 프롬프트에서 뽑는다
                // (어제 시작해 오늘까지 이어진 세션도 알아볼 수 있어야 한다).
                if (entryType == "user")
                {
                    if (session.Title.Length == 0) TryCaptureTitle(root, session);
                    continue;
                }

                // Only process assistant messages with usage data
                if (entryType != "assistant") continue;

                // Check timestamp
                DateTime parsedTs = default;
                if (TryGetNonEmptyString(root, "timestamp", out var tsText))
                {
                    if (DateTime.TryParse(tsText, out parsedTs))
                    {
                        if (parsedTs.ToLocalTime().Date < sinceDate) continue;
                        fileHadActivity = true;
                        var tsUtc = parsedTs.ToUniversalTime();
                        if (tsUtc > stats.LastActivity) stats.LastActivity = tsUtc;
                        if (tsUtc > session.LastActivityUtc) session.LastActivityUtc = tsUtc;
                    }
                }

                // Extract usage from message
                if (!root.TryGetProperty("message", out var msgEl) || msgEl.ValueKind != JsonValueKind.Object) continue;
                if (!msgEl.TryGetProperty("usage", out var usageEl) || usageEl.ValueKind != JsonValueKind.Object) continue;

                // 숫자가 아닌 값(null 등)은 그 필드만 0 이다. 예전에는 GetInt64 예외로 줄이 버려졌는데, 그 전에 더한 필드는
                // 합계에 남아 세션·시간대 합계와 어긋났다.
                JsonNumber.TryReadInt64(usageEl, "input_tokens", out var inp_);
                JsonNumber.TryReadInt64(usageEl, "output_tokens", out var out_);
                JsonNumber.TryReadInt64(usageEl, "cache_read_input_tokens", out var cr_);
                JsonNumber.TryReadInt64(usageEl, "cache_creation_input_tokens", out var cw_);
                stats.TotalInputTokens += inp_;
                stats.TotalOutputTokens += out_;
                stats.TotalCacheReadTokens += cr_;
                stats.TotalCacheWriteTokens += cw_;

                session.TotalTokens += inp_ + out_ + cr_ + cw_;

                // 시간대별 집계 (로컬 시간 기준, parsedTs 재사용)
                if (parsedTs != default)
                    stats.HourlyTokens[parsedTs.ToLocalTime().Hour] += inp_ + out_ + cr_ + cw_;

                // Check for rate limit hit
                if (TryGetNonEmptyString(root, "error", out var error) && error == "rate_limit")
                {
                    stats.HasRateLimitHit = true;
                    // 기록 자체의 시각을 남긴다. 앱을 다시 켜면 같은 기록을 또 읽는데, 그때의 "지금" 으로 알림 키를 만들면
                    // 30분 넘게 뒤에는 같은 사건이 새 사건으로 보여 ntfy 에 다시 나간다. 가장 최근 기록이 이긴다.
                    var isLatest = true;
                    var eventAt = parsedTs != default ? new DateTimeOffset(parsedTs.ToUniversalTime()) : (DateTimeOffset?)null;
                    if (eventAt is { } at)
                    {
                        isLatest = stats.RateLimitAt is not { } prev || at > prev;
                        if (isLatest) stats.RateLimitAt = at;
                    }
                    // 더 새 기록이 기준이 되면 앞 기록의 풀리는 시각은 버린다 — 새 기록에 시각이 없거나 못 읽으면 알림은 기본 문구로
                    // 간다(앞 사건의 시각을 새 사건에 붙이지 않게, PR #368 리뷰).
                    if (isLatest) stats.RateLimitResetAt = null;
                    // Try to extract reset time from message content
                    if (msgEl.TryGetProperty("content", out var contentEl) && contentEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in contentEl.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.Object && TryGetNonEmptyString(item, "text", out var text))
                            {
                                if (text.Contains("resets"))
                                    stats.RateLimitResetTime = text;
                                // 풀리는 시각은 가장 최근 기록의 것만(#265) — 시각 없는 기록이면 지금을 기준으로 읽는다.
                                if (isLatest && RateLimitResetParser.TryParse(text, eventAt ?? DateTimeOffset.Now) is { } resetAt)
                                    stats.RateLimitResetAt = resetAt;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 깨진 줄 하나는 건너뛰되 세어 둔다(#86).
                skipped.Add(ex);
            }
        }

        return fileHadActivity ? new SessionPart(session, sidechain) : null;
    }

    /// <summary>
    /// 세션 식별 정보(id·cwd·브랜치)를 줍는다. 값이 있는 나중 줄이 이긴다 — 세션 도중
    /// 브랜치를 바꿨다면 마지막 상태를 보여주는 쪽이 사용자가 기대하는 값이다.
    /// </summary>
    private static void CaptureSessionMeta(JsonElement root, SessionInfo session)
    {
        if (TryGetNonEmptyString(root, "sessionId", out var id)) session.SessionId = id;
        if (TryGetNonEmptyString(root, "cwd", out var cwd)) session.ProjectPath = cwd;
        if (TryGetNonEmptyString(root, "gitBranch", out var branch)) session.GitBranch = branch;
    }

    private static bool TryGetNonEmptyString(JsonElement root, string name, out string value)
    {
        value = "";
        if (!root.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String) return false;

        var s = el.GetString();
        if (string.IsNullOrEmpty(s)) return false;

        value = s;
        return true;
    }

    /// <summary>
    /// 첫 사람 프롬프트를 세션 제목으로 삼는다. 도구 결과·슬래시 명령 래퍼(&lt;command-name&gt; 등)·
    /// 시스템 주입 문구는 세션을 알아보는 데 도움이 안 되므로 제목으로 쓰지 않는다.
    /// </summary>
    private static void TryCaptureTitle(JsonElement root, SessionInfo session)
    {
        if (IsTrue(root, "isMeta") || IsTrue(root, "isSidechain")) return;
        if (!root.TryGetProperty("message", out var msgEl) || msgEl.ValueKind != JsonValueKind.Object) return;
        if (!msgEl.TryGetProperty("content", out var contentEl)) return;

        string? text = null;
        if (contentEl.ValueKind == JsonValueKind.String)
        {
            text = contentEl.GetString();
        }
        else if (contentEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in contentEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                if (!TryGetNonEmptyString(item, "type", out var itemType) || itemType != "text") continue;
                if (TryGetNonEmptyString(item, "text", out var itemText)) { text = itemText; break; }
            }
        }

        var title = NormalizeTitle(text);
        if (title.Length > 0) session.Title = title;
    }

    private static bool IsTrue(JsonElement root, string name) =>
        root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.True;

    /// <summary>
    /// 제목 한 줄 정규화 — 줄바꿈·연속 공백을 접고, 너무 길면 자른다(끝에 …).
    /// 첫 프롬프트는 붙여 넣은 로그처럼 매우 길 수 있으므로 원문 전체를 나눠 복사하지 않고,
    /// 제목 길이를 넘는 순간 읽기를 멈춘다(#145). 서로게이트 쌍 가운데에서 자르지 않는다.
    /// </summary>
    internal static string NormalizeTitle(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var sb = new System.Text.StringBuilder(MaxTitleLength + 1);
        var pendingSpace = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }
            if (sb.Length == 0 && ch == '<' && StartsWithWrapperTag(text)) return "";
            if (pendingSpace) sb.Append(' ');
            pendingSpace = false;
            sb.Append(ch);
            if (sb.Length > MaxTitleLength) break;
        }

        if (sb.Length <= MaxTitleLength) return sb.ToString();
        var cut = MaxTitleLength;
        if (char.IsHighSurrogate(sb[cut - 1])) cut--;
        return sb.ToString(0, cut).TrimEnd() + "…";
    }

    /// <summary>
    /// 앞 공백 뒤 첫 글자가 Claude Code 가 넣는 래퍼 태그(<c>&lt;command-name&gt;</c>·<c>&lt;local-command-stdout&gt;</c>·
    /// <c>&lt;system-reminder&gt;</c>·<c>&lt;ide_opened_file&gt;</c> …)인지. 이 태그들은 이름에 <c>-</c> 나 <c>_</c> 가 들어가고,
    /// 사용자가 붙여 넣는 HTML(<c>&lt;div&gt;</c>·<c>&lt;!DOCTYPE html&gt;</c>)은 그렇지 않다 — 그래서 <c>&lt;</c> 로 시작하는
    /// 프롬프트를 통째로 버리지 않고 래퍼만 거른다(#145).
    /// </summary>
    private static bool StartsWithWrapperTag(string text)
    {
        var i = 0;
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        if (i >= text.Length || text[i] != '<') return false;
        i++;
        var nameStart = i;
        var hasSeparator = false;
        while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] is '-' or '_'))
        {
            if (text[i] is '-' or '_') hasSeparator = true;
            i++;
        }
        if (i == nameStart || !char.IsAsciiLetter(text[nameStart])) return false;
        // 이름 바로 뒤가 태그를 닫거나 속성으로 이어져야 태그다("<a-b" 로 시작하는 평문은 드물지만 거르지 않는다).
        return hasSeparator && i < text.Length && (text[i] == '>' || char.IsWhiteSpace(text[i]));
    }
}
