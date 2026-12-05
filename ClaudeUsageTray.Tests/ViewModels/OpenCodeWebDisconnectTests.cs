using System.IO;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.ViewModels;

/// <summary>
/// #118: OpenCode 웹 연결은 한 번 저장한 작업공간을 계속 써서, 다른 계정으로 바꾸거나 연결을 끊을 방법이 없었다.
/// 설정 화면의 "연결 해제" 가 쓰는 서비스·뷰모델 경로를 본다. 문구를 Loc 에서 읽으므로 같은 컬렉션에서 직렬로 돈다.
/// </summary>
[Collection("WpfTests")]
public sealed class OpenCodeWebDisconnectTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"opencode-disconnect-{Guid.NewGuid():N}");
    private string DataRoot => Path.Combine(_dir, "session");
    private string OrgPath => Path.Combine(DataRoot, "console-org.txt");

    public void Dispose()
    {
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private OpenCodeWebUsageService ConnectedService()
    {
        Directory.CreateDirectory(DataRoot);
        Assert.True(OpenCodeWebUsageService.WriteOrgId(OrgPath, "org_TEST123"));
        // 세션 쿠키가 들어 있는 WebView2 사용자 데이터 폴더 대신.
        File.WriteAllText(Path.Combine(DataRoot, "Cookies"), "session");
        var service = new OpenCodeWebUsageService(DataRoot);
        Assert.True(service.HasSavedSession);
        return service;
    }

    [Fact]
    public async Task Disconnect_ForgetsTheWorkspaceAndTheSession()
    {
        using (var service = ConnectedService())
        {
            await service.DisconnectAsync();

            Assert.False(service.HasSavedSession);
            Assert.Null(service.SavedOrgId);
            Assert.Null(service.LastError);
        }

        // 이번 실행에서 WebView2 를 만들지 않았으면 세션 폴더째 지운다 — 다시 연결하면 로그인부터 한다.
        Assert.False(File.Exists(OrgPath));
        Assert.False(Directory.Exists(DataRoot));
        using var restarted = new OpenCodeWebUsageService(DataRoot);
        Assert.False(restarted.HasSavedSession);
    }

    [Fact]
    public async Task Disconnect_WithNothingSaved_IsHarmless()
    {
        using var service = new OpenCodeWebUsageService(DataRoot);

        await service.DisconnectAsync();
        await service.DisconnectAsync();

        Assert.False(service.HasSavedSession);
    }

    [Fact]
    public async Task ViewModelDisconnect_DropsTheOfficialQuotaAndOffersSignInAgain()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            using var service = ConnectedService();
            var vm = new OpenCodeViewModel(new OpenCodeUsageMonitor(Path.Combine(_dir, "none.db")),
                new HistoryService(_dir), service);
            var now = DateTimeOffset.Now;
            vm.ApplySyncedWebUsage(new OpenCodeWebUsage
            {
                ObservedAtUtc = now.ToUniversalTime(),
                Rolling = new OpenCodeQuotaWindow { UsagePercent = 0.2, ResetAt = now.AddHours(2) },
                Weekly = new OpenCodeQuotaWindow { UsagePercent = 0.3, ResetAt = now.AddDays(3) },
                Monthly = new OpenCodeQuotaWindow { UsagePercent = 0.4, ResetAt = now.AddDays(20) },
            });
            Assert.True(vm.IsWebConnected);
            Assert.True(vm.HasWebQuota);

            await vm.DisconnectWebUsageAsync();

            Assert.False(vm.IsWebConnected);
            Assert.False(vm.HasWebQuota);
            Assert.True(vm.ShowWebLoginButton);
            Assert.Equal("", vm.WebLoginError);
            Assert.Equal(Loc.ProviderOpenCodeNote, vm.Note);
            Assert.Null(vm.LastSnapshot.OpenCodeDetails?.WebUsage);
        });
    }
}
