using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 설정 파일 읽기·쓰기(#331). 쓰기는 한 잠금 아래에서 임시 파일에 쓴 뒤 바꿔 끼워, 쓰는 도중 앱이 죽어도 원래 파일이
/// 반쯤 쓰인 채로 남지 않는다. 바꿔 끼울 때 직전 파일을 <c>.bak</c> 으로 남긴다. 읽기가 실패하면(깨진 파일) 그 파일을
/// <c>.corrupt-…</c> 로 옆에 옮겨 두고 <c>.bak</c> 에서 읽는다 — 예전에는 기본값을 돌려줘 다음 저장이 모든 설정을 덮어썼다.
/// 일부 값만 바꾸는 곳은 <see cref="Update"/> 로 읽기·바꾸기·쓰기를 한 잠금 안에서 한다(다른 스레드의 저장과 겹쳐
/// 한쪽 변경이 사라지지 않게).
/// </summary>
public class SettingsService
{
    private static readonly string DefaultSettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude", "claude-usage-tray.json");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    /// <summary>프로세스 안의 모든 인스턴스가 같은 파일을 쓰므로 잠금도 하나다.</summary>
    private static readonly object FileLock = new();

    private readonly string _settingsPath;

    /// <summary>없앤 터널 키를 파일에서 지우는 일(#381)을 이 인스턴스가 이미 해 보았는가 — 저장이 실패하는 PC 에서 읽을 때마다 되풀이하지 않게.</summary>
    private bool _removedKeysPurged;

    /// <param name="settingsPath">설정 파일 경로. null 이면 ~/.claude/claude-usage-tray.json (테스트용 주입점).</param>
    public SettingsService(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? DefaultSettingsPath;
    }

    internal string BackupPath => _settingsPath + ".bak";
    private string TempPath => _settingsPath + ".tmp";

    public NotificationSettings Load()
    {
        lock (FileLock) return LoadLocked();
    }

    public void Save(NotificationSettings settings)
    {
        lock (FileLock) SaveLocked(settings);
    }

    /// <summary>
    /// Input : 지금 디스크 값을 받아 저장할 값을 돌려주는 함수(바꿀 것이 없으면 null)
    /// Output: 저장했으면 그 값, 아니면 null
    /// 핵심 로직: 읽기부터 쓰기까지 한 잠금 안에서 한다 — 그 사이에 다른 스레드가 저장한 값을 덮어쓰지 않는다.
    /// </summary>
    public NotificationSettings? Update(Func<NotificationSettings, NotificationSettings?> change)
    {
        lock (FileLock)
        {
            var next = change(LoadLocked());
            if (next is not null) SaveLocked(next);
            return next;
        }
    }

    private NotificationSettings LoadLocked()
    {
        var settings = LoadFromDisk(out var fromMainFile);
        // 예전 파일은 다음 저장 때 새 형식으로 기록된다. 그 전까지는 읽을 때마다 같은 결과로 옮긴다.
        settings.MigrateLegacyProviders();
        var hadRemovedKeys = settings.MigrateRemovedCloudflare();
        // .bak 에서 읽은 값은 저장하지 않는다 — 잠시 못 읽었을 뿐인 원래 파일을 옛 값으로 덮어쓰게 된다.
        if (fromMainFile && !_removedKeysPurged) PurgeRemovedKeys(settings, hadRemovedKeys);
        return settings;
    }

    /// <summary>
    /// 없앤 Cloudflare 키(암호화된 터널 토큰 포함)를 파일과 직전본(.bak)에서 바로 지운다(#381). 다음 저장을 기다리면 설정을 바꾸지 않는
    /// PC 에는 쓰지 않는 토큰이 계속 남는다. 저장은 직전 파일을 .bak 으로 남기므로, .bak 에도 그 키가 있으면 한 번 더 저장한다.
    /// </summary>
    private void PurgeRemovedKeys(NotificationSettings settings, bool hadRemovedKeys)
    {
        _removedKeysPurged = true;
        if (hadRemovedKeys) SaveLocked(settings);
        if (TryRead(BackupPath) is (ReadOutcome.Ok, { } backup) && backup.MigrateRemovedCloudflare()) SaveLocked(settings);
    }

    private NotificationSettings LoadFromDisk(out bool fromMainFile)
    {
        var (outcome, settings) = ReadWithRetry(_settingsPath);
        fromMainFile = outcome == ReadOutcome.Ok;
        switch (outcome)
        {
            case ReadOutcome.Ok:
                return settings!;
            case ReadOutcome.Corrupt:
                // 내용이 깨진 것이 확인된 파일만 옆으로 옮긴다 — 그대로 두면 다음 저장이 덮어써 되살릴 길이 없어진다.
                PreserveCorruptFile();
                break;
            case ReadOutcome.Unreadable:
                // 잠시 못 읽는 것(다른 프로그램이 잠금·권한)은 내용이 멀쩡할 수 있으니 옮기지 않는다(#334 리뷰). 이번에는 직전
                // 정상본으로 시작하고, 다음 저장의 File.Replace 가 이 파일을 .bak 으로 남긴다.
                break;
            // Missing: 바꿔 끼우는 순간에 꺼졌으면 .bak 만 남는다.
        }
        return ReadWithRetry(BackupPath) is (ReadOutcome.Ok, { } backup) ? backup : new NotificationSettings();
    }

    internal enum ReadOutcome { Missing, Ok, Corrupt, Unreadable }

    /// <summary>못 읽으면(잠금 등) 짧게 몇 번 더 본다. 깨진 내용·없는 파일은 다시 봐도 같으므로 바로 돌려준다.</summary>
    private static (ReadOutcome, NotificationSettings?) ReadWithRetry(string path)
    {
        for (var attempt = 1; ; attempt++)
        {
            var result = TryRead(path);
            if (result.Item1 != ReadOutcome.Unreadable || attempt >= 3) return result;
            Thread.Sleep(50);
        }
    }

    /// <summary>
    /// 읽어서 해석한다. 결과를 넷으로 나눈다: 없음, 정상, 내용이 깨짐(빈 파일·JSON 아님 — 옮겨도 되는 것), 읽지 못함(입출력·권한 —
    /// 내용은 모름).
    /// </summary>
    internal static (ReadOutcome, NotificationSettings?) TryRead(string path)
    {
        string json;
        try
        {
            if (!File.Exists(path)) return (ReadOutcome.Missing, null);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            json = reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return (ReadOutcome.Missing, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log($"read {Path.GetFileName(path)} failed: {ex.Message}");
            return (ReadOutcome.Unreadable, null);
        }

        try
        {
            return JsonSerializer.Deserialize<NotificationSettings>(json) is { } settings
                ? (ReadOutcome.Ok, settings)
                : (ReadOutcome.Corrupt, null); // "null"
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            Log($"parse {Path.GetFileName(path)} failed: {ex.Message}");
            return (ReadOutcome.Corrupt, null); // 빈 파일도 여기(JsonException)
        }
    }

    private void PreserveCorruptFile()
    {
        try
        {
            File.Move(_settingsPath, $"{_settingsPath}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log($"keeping corrupt settings failed: {ex.Message}");
        }
    }

    private void SaveLocked(NotificationSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, JsonOpts);
            // Claude Code 를 쓰지 않는 PC 에는 ~/.claude 가 없다 — 만들지 않으면 설정이 조용히 저장되지 않는다(#390).
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_settingsPath))!);
            using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(_settingsPath))
                File.Replace(TempPath, _settingsPath, BackupPath, ignoreMetadataErrors: true);
            else
                File.Move(TempPath, _settingsPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or ArgumentException or NotSupportedException or JsonException)
        {
            // 저장 실패는 앱을 멈추지 않는다 — 디스크 가득·권한, 그리고 JSON 으로 쓸 수 없는 값(NaN·∞ 는 ArgumentException,
            // #334 리뷰). 원래 파일은 그대로 남는다: 직렬화는 임시 파일을 쓰기 전에, 쓰기 실패는 바꿔 끼우기 전에 일어난다.
            Log($"save failed: {ex.Message}");
        }
    }

    private static void Log(string message)
    {
#if DEBUG
        System.Diagnostics.Debug.WriteLine($"[SettingsService] {message}");
#else
        GC.KeepAlive(message);
#endif
    }
}
