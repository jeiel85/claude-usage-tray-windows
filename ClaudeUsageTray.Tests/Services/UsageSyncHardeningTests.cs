using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// 공유 폴더 동기화 하드닝 — 빈 스냅샷 쓰기 줄이기(#113), 계정 식별자로 다른 계정 값 거르기(#113·#363),
/// 시간대가 다른 PC 의 날짜 폴더(#158), 경로 조각 충돌(#344), Codex 크레딧 동기화(#353·#367).
/// </summary>
public sealed class UsageSyncHardeningTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"usage-sync-hardening-{Guid.NewGuid():N}");
    private string SyncRoot => Path.Combine(_tempRoot, "sync");

    private static DateTimeOffset Local(int day, int hour, int minute) =>
        new(new DateTime(2026, 9, day, hour, minute, 0, DateTimeKind.Local));

    // ---------- #344 경로 조각 ----------

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("a..b")]
    [InlineData("../../etc")]
    public void SanitizePathPart_NeverLeavesTraversalSegments(string input)
    {
        var part = UsageSyncService.SanitizePathPart(input);

        Assert.DoesNotContain("..", part, StringComparison.Ordinal);
        Assert.NotEqual(".", part);
        Assert.DoesNotContain('/', part);
        Assert.DoesNotContain('\\', part);
    }

    [Fact]
    public void SanitizePathPart_KeepsDifferentDotDotValuesApart()
    {
        var first = UsageSyncService.SanitizePathPart("pc..one");
        var second = UsageSyncService.SanitizePathPart("pc..two");

        Assert.NotEqual(first, second);
        // 같은 값은 늘 같은 이름 — 다음 쓰기가 같은 파일을 덮어써야 한다.
        Assert.Equal(first, UsageSyncService.SanitizePathPart("pc..one"));
    }

    [Theory]
    [InlineData("claude")]
    [InlineData("2026-11-23")]
    [InlineData("0123456789abcdef0123456789abcdef")]
    [InlineData("v1.2.3")]
    public void SanitizePathPart_LeavesNormalIdsAlone(string input) =>
        Assert.Equal(input, UsageSyncService.SanitizePathPart(input));

    // ---------- #113 빈 스냅샷 쓰기 ----------

    [Fact]
    public void UnchangedSnapshotWithoutQuota_IsNotRewrittenUntilTheHeartbeat()
    {
        var now = Local(24, 12, 0);
        var clock = now;
        var service = new UsageSyncService(Path.Combine(_tempRoot, "appdata"), () => clock, "desktop");

        var path = service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null, new UsageSyncLocalTotals()));
        var firstObserved = ReadSnapshot(path).ObservedAtUtc;

        clock = now.AddMinutes(10);
        service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null, new UsageSyncLocalTotals()));
        Assert.Equal(firstObserved, ReadSnapshot(path).ObservedAtUtc);

        // 읽는 쪽 토큰 신선도(최소 1시간)보다 짧은 간격으로는 다시 써서 이 PC 가 합산에서 빠지지 않게 한다.
        clock = now.Add(UsageSyncService.UnchangedRewriteInterval).AddMinutes(1);
        service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null, new UsageSyncLocalTotals()));
        Assert.Equal(clock.ToUniversalTime(), ReadSnapshot(path).ObservedAtUtc);
        Assert.True(UsageSyncService.UnchangedRewriteInterval < TimeSpan.FromHours(1));
    }

    [Fact]
    public void ChangedTotals_AreWrittenRightAway()
    {
        var now = Local(24, 12, 0);
        var clock = now;
        var service = new UsageSyncService(Path.Combine(_tempRoot, "appdata"), () => clock, "desktop");

        var path = service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null, new UsageSyncLocalTotals()));
        clock = now.AddMinutes(2);
        service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null,
            new UsageSyncLocalTotals { OutputTokens = 10 }));

        Assert.Equal(10, ReadSnapshot(path).LocalTotals.OutputTokens);
    }

    [Fact]
    public void SnapshotWithQuota_IsAlwaysWritten_SoReadersSeeANewObservation()
    {
        var now = Local(24, 12, 0);
        var clock = now;
        var service = new UsageSyncService(Path.Combine(_tempRoot, "appdata"), () => clock, "desktop");
        UsageSyncQuotaSnapshot Quota() => new() { HasData = true, ShortUsagePercent = 0.3, ShortResetAt = now.AddHours(2) };

        var path = service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, Quota(), new UsageSyncLocalTotals()));
        clock = now.AddMinutes(2);
        service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, Quota(), new UsageSyncLocalTotals()));

        Assert.Equal(clock.ToUniversalTime(), ReadSnapshot(path).Quota!.ObservedAtUtc);
    }

    [Fact]
    public void DeletedFile_IsWrittenAgainEvenWhenNothingChanged()
    {
        var now = Local(24, 12, 0);
        var clock = now;
        var service = new UsageSyncService(Path.Combine(_tempRoot, "appdata"), () => clock, "desktop");

        var path = service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null, new UsageSyncLocalTotals()));
        File.Delete(path);
        clock = now.AddMinutes(2);
        service.WriteSnapshot(SyncRoot, service.CreateSnapshot(UsageProviderKind.Codex, null, null, new UsageSyncLocalTotals()));

        Assert.True(File.Exists(path));
    }

    // ---------- #113·#363 계정 식별자 ----------

    [Fact]
    public void QuotaFromAnotherSignedInAccount_IsNotPicked()
    {
        var now = Local(24, 12, 0);
        var mine = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Antigravity, "me@example.com");
        var theirs = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Antigravity, "other@example.com");
        WriteCodex("mine-pc", now.AddMinutes(-3), 0.2, now.AddHours(1), mine);
        WriteCodex("their-pc", now.AddMinutes(-1), 0.9, now.AddHours(1), theirs);

        var candidates = Select("reader", now, mine);

        Assert.Equal("mine-pc", candidates.Fresh?.DeviceName);
    }

    [Fact]
    public void SignedOutReaderAndOldSnapshots_StillShareTheFolder()
    {
        var now = Local(24, 12, 0);
        var theirs = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Codex, "acct-2");
        WriteCodex("old-pc", now.AddMinutes(-3), 0.2, now.AddHours(1), accountIdHash: null);
        WriteCodex("their-pc", now.AddMinutes(-1), 0.9, now.AddHours(1), theirs);

        // 로그인하지 않은 PC 는 계정을 가를 수 없다 — 지금까지처럼 가장 최근 값.
        Assert.Equal("their-pc", Select("reader", now, accountIdHash: null).Fresh?.DeviceName);
        // 계정을 아는 PC 도 계정 표시가 없는 예전 PC 의 값은 받는다.
        var mine = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Codex, "acct-1");
        Assert.Equal("old-pc", Select("reader", now, mine).Fresh?.DeviceName);
    }

    [Fact]
    public void AccountIdHash_IsNotTheRawIdentifier()
    {
        var hash = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Antigravity, "me@example.com");

        Assert.NotNull(hash);
        Assert.DoesNotContain("example", hash!, StringComparison.OrdinalIgnoreCase);
        Assert.Null(UsageSyncService.BuildAccountIdHash(UsageProviderKind.Antigravity, " "));
    }

    // ---------- #158 시간대가 다른 PC ----------

    [Fact]
    public void QuotaWrittenUnderTomorrowsDate_ByAPcAheadInTime_IsPicked()
    {
        var now = Local(24, 12, 0);
        WriteCodex("reader", now.AddMinutes(-4), 0.1, now.AddHours(1));
        // 시간대가 앞선 PC 는 같은 순간에 이미 다음 날이다.
        WriteCodex("ahead-pc", now.AddMinutes(-1), 0.7, now.AddHours(1), localDate: "2026-09-25");

        Assert.Equal("ahead-pc", Select("reader", now, null).Fresh?.DeviceName);
    }

    [Fact]
    public void YesterdaysFolderStillBeingWritten_ByAPcBehindInTime_IsReadEvenAfterATodayObservation()
    {
        var now = Local(24, 12, 0);
        WriteCodex("reader", now.AddMinutes(-4), 0.1, now.AddHours(1));
        var behind = WriteCodex("behind-pc", now.AddMinutes(-1), 0.6, now.AddHours(1), localDate: "2026-09-23");
        File.SetLastWriteTime(behind, now.AddMinutes(-1).LocalDateTime);

        Assert.Equal("behind-pc", Select("reader", now, null).Fresh?.DeviceName);
    }

    [Fact]
    public void YesterdaysFolderNotWrittenSinceMidnight_IsNotReadOnceTodayHasAnObservation()
    {
        var now = Local(24, 12, 0);
        WriteCodex("reader", now.AddMinutes(-4), 0.1, now.AddHours(1));
        // 어제 폴더의 값(관측 시각이 이상하게 새로워도)은 자정 전에 쓰인 파일이면 읽지 않는다 — 예전 최적화 유지.
        var old = WriteCodex("old-pc", now.AddMinutes(-1), 0.6, now.AddHours(1), localDate: "2026-09-23");
        File.SetLastWriteTime(old, Local(23, 22, 0).LocalDateTime);

        Assert.Equal("reader", Select("reader", now, null).Fresh?.DeviceName);
    }

    // ---------- #353·#367 Codex 크레딧 ----------

    [Fact]
    public void CodexSyncQuota_CarriesCredits_EvenWithoutResetTimes()
    {
        var local = new ProviderUsageSnapshot { Credits = new CodexCredits(12.5m, false) };

        var quota = MainViewModel.CreateProviderSyncQuotaSnapshot(UsageProviderKind.Codex, local, Local(24, 12, 0));

        Assert.NotNull(quota);
        Assert.False(quota!.HasData);
        Assert.Equal(12.5m, quota.CodexCredits!.Balance);
        Assert.Equal(Local(24, 12, 0), quota.CreditsObservedAtUtc);
    }

    [Fact]
    public void OtherProviders_DoNotGetCodexCredits()
    {
        var local = new ProviderUsageSnapshot { Credits = new CodexCredits(12.5m, false) };

        Assert.Null(MainViewModel.CreateProviderSyncQuotaSnapshot(UsageProviderKind.OpenCode, local, Local(24, 12, 0)));
    }

    [Fact]
    public void MobileFeed_SendsCreditsOnlyQuota_WhenThereIsNoQuota()
    {
        var quota = MainViewModel.WithMobileCredits(null, null, new CodexCredits(3m, false), Local(24, 12, 0));

        Assert.NotNull(quota);
        Assert.False(quota!.HasData);
        Assert.Equal(3m, quota.CodexCredits!.Balance);
        Assert.Null(MainViewModel.WithMobileCredits(null, null, null, Local(24, 12, 0)));
    }

    [Fact]
    public void SyncedCodexCredits_FillInWhenThisPcCouldNotReadThem()
    {
        var now = Local(24, 12, 0);
        var older = SnapshotWithCredits(now.AddHours(-3), 1m);
        var newer = SnapshotWithCredits(now.AddMinutes(-5), 7m);
        var tooOld = SnapshotWithCredits(now.AddDays(-2), 99m);

        var picked = MainViewModel.SelectCodexCredits(new ProviderUsageSnapshot { DataSource = "log" }, [older, newer, tooOld], now);

        Assert.Equal(7m, picked!.Balance);
    }

    // PC A 는 10:00 할당량을 이은 채 12:00 에 크레딧만 새로 읽었고, PC B 는 11:00 에 크레딧을 보냈다 — A 의 크레딧이 더 새것이다
    // (예전에는 이어 붙인 할당량 시각 10:00 으로 비교해 B 의 옛 잔액을 골랐다, Backlog).
    [Fact]
    public void SyncedCodexCredits_ArePickedByTheirOwnReadTime()
    {
        var now = Local(24, 12, 5);
        var keptQuotaWithNewCredits = SnapshotWithCredits(Local(24, 10, 0), 3m);
        keptQuotaWithNewCredits.Quota!.HasData = true;
        keptQuotaWithNewCredits.Quota.CreditsObservedAtUtc = Local(24, 12, 0);
        keptQuotaWithNewCredits.ObservedAtUtc = Local(24, 12, 0);
        var otherPc = SnapshotWithCredits(Local(24, 11, 0), 8m);
        otherPc.Quota!.CreditsObservedAtUtc = Local(24, 11, 0);

        var picked = MainViewModel.SelectCodexCredits(new ProviderUsageSnapshot { DataSource = "log" }, [otherPc, keptQuotaWithNewCredits], now);

        Assert.Equal(3m, picked!.Balance);
    }

    [Fact]
    public void DirectApiRead_IsTheAnswerEvenWithoutCredits()
    {
        var now = Local(24, 12, 0);
        var local = new ProviderUsageSnapshot { DataSource = CodexUsageMonitor.DirectApiSource, Credits = null };

        Assert.Null(MainViewModel.SelectCodexCredits(local, [SnapshotWithCredits(now, 7m)], now));
    }

    // 할당량 조회가 실패해 크레딧만 읽힌 쓰기는 직전 할당량을 잇되, 크레딧은 새 값이어야 한다(PR #368 리뷰).
    [Fact]
    public void KeptQuota_CarriesTheNewlyReadCredits()
    {
        var now = Local(24, 12, 0);
        WriteCodex("pc-a", now.AddMinutes(-10), 0.4, now.AddHours(3));

        var writer = CreateService("pc-a", now);
        var creditsOnly = writer.CreateSnapshot(UsageProviderKind.Codex, null,
            new UsageSyncQuotaSnapshot { HasData = false, CodexCredits = new UsageSyncCodexCredits { Balance = 9m }, CreditsObservedAtUtc = now },
            new UsageSyncLocalTotals());
        var path = writer.WriteSnapshot(SyncRoot, creditsOnly);

        var written = System.Text.Json.JsonSerializer.Deserialize<UsageSyncSnapshot>(File.ReadAllText(path),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        Assert.True(written.Quota!.HasData);
        Assert.Equal(0.4, written.Quota.ShortUsagePercent);
        Assert.Equal(9m, written.Quota.CodexCredits!.Balance);
        Assert.Equal(now, written.Quota.CreditsObservedAtUtc);
        Assert.Equal(now.AddMinutes(-10), written.Quota.ObservedAtUtc);
    }

    // 같은 날 다른 계정으로 바꾼 PC 는 옛 계정의 할당량·크레딧을 새 계정 이름으로 잇지 않는다(PR #368 리뷰).
    [Fact]
    public void KeptQuota_IsNotCarriedAcrossAnAccountSwitch()
    {
        var now = Local(24, 12, 0);
        var accountA = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Codex, "acct-a");
        var accountB = UsageSyncService.BuildAccountIdHash(UsageProviderKind.Codex, "acct-b");
        WriteCodex("pc-a", now.AddMinutes(-10), 0.4, now.AddHours(3), accountA);

        var writer = CreateService("pc-a", now);
        var failedForB = writer.CreateSnapshot(UsageProviderKind.Codex, null,
            new UsageSyncQuotaSnapshot { HasData = false }, new UsageSyncLocalTotals());
        failedForB.AccountIdHash = accountB;
        var path = writer.WriteSnapshot(SyncRoot, failedForB);

        var written = System.Text.Json.JsonSerializer.Deserialize<UsageSyncSnapshot>(File.ReadAllText(path),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        Assert.Equal(accountB, written.AccountIdHash);
        Assert.False(written.Quota is { HasData: true });
    }

    // 날짜가 이미 바뀐 시간대의 PC 가 쓴 크레딧(내일 날짜 폴더)도 받는 PC 가 고른다(#158, PR #368 리뷰).
    [Fact]
    public void CreditsFromAPcOnTheNextLocalDate_AreSelected()
    {
        var now = Local(24, 12, 0);
        var today = DateOnly.FromDateTime(now.LocalDateTime);
        var ahead = CreateService("pc-ahead", now);
        var snapshot = ahead.CreateSnapshot(UsageProviderKind.Codex, null,
            new UsageSyncQuotaSnapshot { HasData = false, ObservedAtUtc = now, CodexCredits = new UsageSyncCodexCredits { Balance = 11m } },
            new UsageSyncLocalTotals());
        snapshot.LocalDate = today.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        ahead.WriteSnapshot(SyncRoot, snapshot);

        var reader = CreateService("pc-here", now);
        var todayOnly = reader.ReadSnapshots(SyncRoot, UsageProviderKind.Codex, null, today).Snapshots;
        var pool = MainViewModel.WithAdjacentFolderDates(reader, SyncRoot, UsageProviderKind.Codex, today, todayOnly).ToList();

        var local = new ProviderUsageSnapshot { DataSource = "log" };
        Assert.Null(MainViewModel.SelectCodexCredits(local, todayOnly, now));
        Assert.Equal(11m, MainViewModel.SelectCodexCredits(local, pool, now)!.Balance);
        Assert.Empty(MainViewModel.WithAdjacentFolderDates(reader, "", UsageProviderKind.Codex, today, []));
    }

    private static UsageSyncSnapshot SnapshotWithCredits(DateTimeOffset observedAt, decimal balance) => new()
    {
        ObservedAtUtc = observedAt,
        Quota = new UsageSyncQuotaSnapshot
        {
            HasData = false,
            ObservedAtUtc = observedAt,
            CodexCredits = new UsageSyncCodexCredits { Balance = balance },
        },
    };

    // ---------- helpers ----------

    private UsageSyncQuotaCandidates Select(string device, DateTimeOffset now, string? accountIdHash)
    {
        var reader = CreateService(device, now);
        var today = DateOnly.FromDateTime(now.LocalDateTime);
        var read = reader.ReadSnapshots(SyncRoot, UsageProviderKind.Codex, null, today);
        return reader.SelectQuotaCandidates(SyncRoot, UsageProviderKind.Codex, null, today, read.Snapshots,
            TimeSpan.FromMinutes(5), accountIdHash);
    }

    private string WriteCodex(string device, DateTimeOffset observedAt, double percent, DateTimeOffset resetAt,
        string? accountIdHash = null, string? localDate = null)
    {
        var writer = CreateService(device, observedAt);
        var snapshot = writer.CreateSnapshot(UsageProviderKind.Codex, null,
            new UsageSyncQuotaSnapshot { HasData = true, ShortUsagePercent = percent, ShortResetAt = resetAt },
            new UsageSyncLocalTotals());
        snapshot.AccountIdHash = accountIdHash;
        if (localDate != null) snapshot.LocalDate = localDate;
        return writer.WriteSnapshot(SyncRoot, snapshot);
    }

    private UsageSyncService CreateService(string deviceName, DateTimeOffset now) =>
        new(Path.Combine(_tempRoot, "appdata", deviceName), () => now, deviceName);

    private static UsageSyncSnapshot ReadSnapshot(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return JsonSerializer.Deserialize<UsageSyncSnapshot>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }
}
