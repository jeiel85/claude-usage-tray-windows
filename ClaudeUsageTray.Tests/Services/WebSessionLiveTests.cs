using System.IO;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Tests.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// #356: 두 웹 세션 서비스가 공통 <see cref="WebDocumentFetcher"/> 로 실제 WebView2 에서 문서를 열고 그 안에서 API 를 부르는지
/// 로그인 없이 본다 — 새 세션 폴더라 두 사이트 모두 "로그아웃" 으로 답해야 한다(탐색·스크립트 실행·웹 메시지가 모두 돌아야 나오는 답).
/// 실제 사이트를 부르므로 Network.
/// </summary>
[Collection("WpfTests")]
[Trait("Category", "Network")]
public sealed class WebSessionLiveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"cut-websession-{Guid.NewGuid():N}");

    public void Dispose()
    {
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    [Fact]
    public async Task OpenCode_FreshSession_ReadsAsSignedOut()
    {
        await WpfTestHost.RunAsync(() => { }); // 테스트용 Application·디스패처를 먼저 띄운다.
        using var service = new OpenCodeWebUsageService(Path.Combine(_dir, "opencode"));

        var read = await service.TryGetUsageAsync();

        Assert.True(read.State == OpenCodeWebSessionState.SignedOut, $"{read.State}: {service.LastError}");
    }

    [Fact]
    public async Task Console_FreshSession_ReadsAsSignedOut()
    {
        await WpfTestHost.RunAsync(() => { });
        var dataRoot = Path.Combine(_dir, "console");
        Directory.CreateDirectory(dataRoot);
        // 저장한 조직이 있어야 자동 조회를 한다 — 아무 조직이나 넣어 둔다(로그인 전이라 조직 목록이 로그아웃으로 답한다).
        ClaudeConsoleCreditService.WriteOrgId(Path.Combine(dataRoot, "console-org.txt"), Guid.NewGuid().ToString("D"));
        using var service = new ClaudeConsoleCreditService(dataRoot);

        var read = await service.TryGetCreditsAsync();

        Assert.True(read.State == ClaudeConsoleSessionState.SignedOut, $"{read.State}: {service.LastError}");
    }
}
