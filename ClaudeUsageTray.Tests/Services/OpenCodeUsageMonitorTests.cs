using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

public sealed class OpenCodeUsageMonitorTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"opencode-usage-{Guid.NewGuid():N}.db");

    [Fact]
    public void GetSnapshot_ReportsActualPeriodsWithoutInventingQuota()
    {
        var now = new DateTimeOffset(2026, 8, 10, 12, 0, 0, TimeSpan.FromHours(9));
        CreateDatabase();
        InsertUsage(now.AddHours(-1), 100, 50, 10, 0, 0.50m);
        InsertUsage(now.AddHours(-6), 30, 20, 0, 0, 0.20m);
        InsertUsage(now.AddDays(-8), 7, 3, 0, 0, 0.10m);
        InsertLimit(now.AddMinutes(-10), "FreeUsageLimitError", "7200");

        var snapshot = new OpenCodeUsageMonitor(_dbPath).GetSnapshot(now);

        Assert.True(snapshot.HasData);
        Assert.Equal(0, snapshot.ShortUsagePercent);
        Assert.NotNull(snapshot.OpenCodeDetails);
        Assert.Equal(160, snapshot.OpenCodeDetails.LastFiveHours.Tokens);
        Assert.Equal(210, snapshot.OpenCodeDetails.LastSevenDays.Tokens);
        Assert.Equal(220, snapshot.OpenCodeDetails.ThisMonth.Tokens);
        Assert.Equal(0.50m, snapshot.OpenCodeDetails.LastFiveHours.CostUsd);
        Assert.Equal("free", snapshot.OpenCodeDetails.LimitKind);
        Assert.Equal(now.AddMinutes(-10).AddHours(2), snapshot.OpenCodeDetails.RetryAt);
    }

    // #201: 토큰·비용 값 하나가 숫자가 아니어도(null·문자열) 그 행의 나머지 값은 집계한다.
    // JsonElement.TryGetInt64/TryGetDecimal 은 숫자가 아닌 요소에서 예외를 던져, 예전에는 그 행 전체가 빠졌다.
    [Fact]
    public void GetSnapshot_NonNumericTokenValues_SkipOnlyThatField()
    {
        // 이 PC 의 오늘 정오 — 고정 시각(+09:00)은 어떤 시간대에서는 현지 자정 근처라 행이 "어제" 로 빠진다.
        var now = new DateTimeOffset(DateTime.Today.AddHours(12));
        CreateDatabase();
        Insert(new
        {
            role = "assistant",
            time = new { created = now.AddMinutes(-10).ToUnixTimeMilliseconds() },
            tokens = new { input = (long?)null, output = 50, cache = new { read = "10", write = 5 } },
            cost = (decimal?)null,
        });

        var snapshot = new OpenCodeUsageMonitor(_dbPath).GetSnapshot(now);

        Assert.True(snapshot.HasData);
        Assert.Equal(1, snapshot.RequestCount);
        Assert.Equal(0, snapshot.TotalInputTokens);
        Assert.Equal(50, snapshot.TotalOutputTokens);
        Assert.Equal(0, snapshot.TotalCacheReadTokens);
        Assert.Equal(5, snapshot.TotalCacheWriteTokens);
        Assert.NotNull(snapshot.OpenCodeDetails);
        Assert.Equal(55, snapshot.OpenCodeDetails.LastFiveHours.Tokens);
        Assert.Equal(0m, snapshot.OpenCodeDetails.LastFiveHours.CostUsd);
    }

    // #86: retry-after 가 터무니없는 값이면 AddSeconds 가 던져 그 행(토큰 포함)이 "읽지 못한 행" 으로 빠졌다.
    // 그 값만 버리고(풀리는 시각 모름 → 한도 표시 없음) 토큰은 센다.
    [Fact]
    public void GetSnapshot_AbsurdRetryAfter_KeepsTheRowTokens()
    {
        const string retryAfter = "1e300";
        var now = new DateTimeOffset(DateTime.Today.AddHours(12));
        CreateDatabase();
        Insert(new
        {
            role = "assistant",
            time = new { created = now.AddMinutes(-10).ToUnixTimeMilliseconds() },
            tokens = new { input = 100, output = 50, cache = new { read = 0, write = 0 } },
            error = new { data = new { responseBody = "GoUsageLimitError", responseHeaders = new Dictionary<string, string> { ["retry-after"] = retryAfter } } },
        });

        var snapshot = new OpenCodeUsageMonitor(_dbPath).GetSnapshot(now);

        Assert.True(snapshot.HasData);
        Assert.Equal(100, snapshot.TotalInputTokens);
        Assert.Equal(50, snapshot.TotalOutputTokens);
        Assert.NotNull(snapshot.OpenCodeDetails);
        Assert.Null(snapshot.OpenCodeDetails.RetryAt);
        Assert.Null(snapshot.OpenCodeDetails.LimitKind);
    }

    private void CreateDatabase()
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE message (data TEXT NOT NULL)";
        command.ExecuteNonQuery();
    }

    private void InsertUsage(DateTimeOffset created, long input, long output, long cacheRead, long cacheWrite, decimal cost)
    {
        Insert(new
        {
            role = "assistant",
            time = new { created = created.ToUnixTimeMilliseconds() },
            tokens = new { input, output, cache = new { read = cacheRead, write = cacheWrite } },
            cost
        });
    }

    private void InsertLimit(DateTimeOffset created, string errorName, string retryAfter)
    {
        Insert(new
        {
            role = "assistant",
            time = new { created = created.ToUnixTimeMilliseconds() },
            error = new { data = new { responseBody = errorName, responseHeaders = new Dictionary<string, string> { ["retry-after"] = retryAfter } } }
        });
    }

    private void Insert(object value)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO message(data) VALUES (@data)";
        command.Parameters.AddWithValue("@data", JsonSerializer.Serialize(value));
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath)) File.Delete(_dbPath);
    }

    // 로그인 파일에는 OpenCode 자체 로그인 말고 다른 공급자 키도 함께 들어 있다.
    [Fact]
    public void TryReadAuthProviderId_PicksOpenCodeEntryOnly()
    {
        var authPath = Path.Combine(Path.GetTempPath(), $"opencode-auth-{Guid.NewGuid():N}.json");
        File.WriteAllText(authPath,
            """{"anthropic":{"type":"oauth"},"opencode-go":{"type":"api","key":"redacted"}}""");
        try
        {
            Assert.Equal("opencode-go", OpenCodeUsageMonitor.TryReadAuthProviderId(authPath));
        }
        finally
        {
            File.Delete(authPath);
        }
    }

    [Fact]
    public void TryReadAuthProviderId_ReturnsNullWithoutOpenCodeEntry()
    {
        var authPath = Path.Combine(Path.GetTempPath(), $"opencode-auth-{Guid.NewGuid():N}.json");
        File.WriteAllText(authPath, """{"anthropic":{"type":"oauth"}}""");
        try
        {
            Assert.Null(OpenCodeUsageMonitor.TryReadAuthProviderId(authPath));
        }
        finally
        {
            File.Delete(authPath);
        }
    }

    [Fact]
    public void TryReadAuthProviderId_ReturnsNullWhenFileMissing()
        => Assert.Null(OpenCodeUsageMonitor.TryReadAuthProviderId(
            Path.Combine(Path.GetTempPath(), $"opencode-missing-{Guid.NewGuid():N}.json")));

    // #149: 배지가 안 뜰 때 이유를 로그로 남긴다 — 항목 이름만, 값(API 키)은 남기지 않는다. 파일이 없으면 평범한 상태라 남기지 않는다.
    [Theory]
    [InlineData("""{"anthropic":{"type":"api","key":"sk-secret-value"},"openai":{"type":"oauth"}}""", "entries: anthropic, openai")]
    [InlineData("""{}""", "no entries")]
    [InlineData("""[1,2]""", "not an object")]
    [InlineData("""{ broken""", "unreadable")]
    public void TryReadAuthProviderId_ExplainsAMissingBadge_WithoutValues(string json, string expected)
    {
        var authPath = Path.Combine(Path.GetTempPath(), $"opencode-auth-{Guid.NewGuid():N}.json");
        File.WriteAllText(authPath, json);
        try
        {
            Assert.Null(OpenCodeUsageMonitor.TryReadAuthProviderId(authPath, out var diagnostic));
            Assert.Contains(expected, diagnostic);
            Assert.DoesNotContain("sk-secret", diagnostic);
        }
        finally
        {
            File.Delete(authPath);
        }
    }

    [Fact]
    public void TryReadAuthProviderId_HasNoDiagnostic_WhenFoundOrFileMissing()
    {
        var authPath = Path.Combine(Path.GetTempPath(), $"opencode-auth-{Guid.NewGuid():N}.json");
        Assert.Null(OpenCodeUsageMonitor.TryReadAuthProviderId(authPath, out var missing));
        Assert.Null(missing);

        File.WriteAllText(authPath, """{"opencode-go":{"type":"api","key":"x"}}""");
        try
        {
            Assert.Equal("opencode-go", OpenCodeUsageMonitor.TryReadAuthProviderId(authPath, out var found));
            Assert.Null(found);
        }
        finally
        {
            File.Delete(authPath);
        }
    }
}
