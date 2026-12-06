using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// #115: OpenCode 로컬 DB 의 형식이 바뀌면 기간 집계가 "오늘 사용 없음" 으로 조용히 비었다. 형식 변화로 안내한다.
/// Loc 문구를 비교하므로 Loc 을 쓰는 다른 테스트와 같은 컬렉션에서 돈다.
/// </summary>
[Collection("WpfTests")]
public sealed class OpenCodeDbFormatTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"opencode-format-{Guid.NewGuid():N}.db");
    private static readonly DateTimeOffset Now = new(DateTime.Today.AddHours(12));

    public void Dispose() => DeleteDatabase();

    private void DeleteDatabase()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_dbPath); } catch (IOException) { }
    }

    [Fact]
    public void RenamedTokensField_IsReportedAsAFormatChange()
    {
        CreateTable("CREATE TABLE message (data TEXT NOT NULL)");
        for (var i = 0; i < 3; i++)
            Insert(new { role = "assistant", time = new { created = Now.AddMinutes(-10 - i).ToUnixTimeMilliseconds() }, usage = new { input = 10 } });

        var snapshot = new OpenCodeUsageMonitor(_dbPath).GetSnapshot(Now);

        Assert.False(snapshot.HasData);
        Assert.Equal(Loc.OpenCodeDbFormatChanged, snapshot.ErrorMessage);
    }

    [Fact]
    public void MovedCreatedTime_IsReportedAsAFormatChange()
    {
        CreateTable("CREATE TABLE message (data TEXT NOT NULL)");
        Insert(new { role = "assistant", createdAt = Now.AddMinutes(-10).ToUnixTimeMilliseconds(), tokens = new { input = 10 } });

        var snapshot = new OpenCodeUsageMonitor(_dbPath).GetSnapshot(Now);

        Assert.Equal(Loc.OpenCodeDbFormatChanged, snapshot.ErrorMessage);
    }

    [Fact]
    public void MissingTable_IsReportedAsAFormatChange()
    {
        CreateTable("CREATE TABLE messages_v2 (data TEXT NOT NULL)");

        var snapshot = new OpenCodeUsageMonitor(_dbPath).GetSnapshot(Now);

        Assert.Equal(Loc.OpenCodeDbFormatChanged, snapshot.ErrorMessage);
    }

    [Fact]
    public void QuietDayWithTheSameFormat_StillSaysNoUsageToday()
    {
        CreateTable("CREATE TABLE message (data TEXT NOT NULL)");
        // 지난달 기록만 있는 DB — 형식은 그대로라 "오늘 사용 없음" 이 맞다.
        Insert(new { role = "assistant", time = new { created = Now.AddDays(-40).ToUnixTimeMilliseconds() }, tokens = new { input = 10 } });

        Assert.Equal(Loc.OpenCodeNoUsageToday, new OpenCodeUsageMonitor(_dbPath).GetSnapshot(Now).ErrorMessage);

        // 빈 DB 도 마찬가지.
        DeleteDatabase();
        CreateTable("CREATE TABLE message (data TEXT NOT NULL)");
        Assert.Equal(Loc.OpenCodeNoUsageToday, new OpenCodeUsageMonitor(_dbPath).GetSnapshot(Now).ErrorMessage);
    }

    [Theory]
    [InlineData(2, 0, 0, false)] // 행이 적으면 판단하지 않는다
    [InlineData(3, 0, 0, true)]
    [InlineData(3, 1, 0, false)]
    [InlineData(4, 0, 4, true)]
    public void FormatProblemNeedsEnoughRows(int scanned, int withTokens, int unreadable, bool expected) =>
        Assert.Equal(expected, OpenCodeUsageMonitor.DescribeFormatProblem(scanned, withTokens, unreadable) != null);

    private void CreateTable(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private void Insert(object data)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO message (data) VALUES (@data)";
        command.Parameters.AddWithValue("@data", JsonSerializer.Serialize(data));
        command.ExecuteNonQuery();
    }
}
