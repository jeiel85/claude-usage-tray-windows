using System.Text.Json;
using ClaudeUsageTray.Services;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// #356: Console 크레딧·OpenCode 웹 사용량이 같이 쓰는 문서 안 fetch 의 기다림. WebView2 없이 스크립트 실행을 바꿔 끼운다.
/// </summary>
public sealed class WebDocumentFetcherTests
{
    private static WebDocumentFetcher Fetcher(TimeSpan? timeout = null) =>
        new(_ => true, timeout ?? TimeSpan.FromSeconds(5), "test");

    private static string Reply(string id, int status, string body) =>
        JsonSerializer.Serialize(new { id, status, body });

    [Fact]
    public async Task ReplyForThisRequest_IsReturned()
    {
        var fetcher = Fetcher();
        string? sentId = null;

        var response = await fetcher.FetchCoreAsync(
            script =>
            {
                // 스크립트가 끝난 뒤 웹 메시지가 따로 온다 — 다른 요청의 답은 무시한다.
                Assert.False(fetcher.Deliver(Reply("someone-else", 200, "x")));
                Assert.True(fetcher.Deliver(Reply(sentId!, 200, "{\"ok\":true}")));
                return Task.CompletedTask;
            },
            id => { sentId = id; return "script"; },
            CancellationToken.None);

        Assert.Equal(new ConsoleResponse(200, "{\"ok\":true}"), response);
        Assert.Equal(0, fetcher.PendingCount);
    }

    [Fact]
    public async Task NoReply_TimesOutAsNoResponse()
    {
        var fetcher = Fetcher(TimeSpan.FromMilliseconds(50));

        var response = await fetcher.FetchCoreAsync(_ => Task.CompletedTask, _ => "script", CancellationToken.None);

        Assert.Equal(ConsoleResponse.NoResponse, response);
        Assert.Equal(0, fetcher.PendingCount);
    }

    [Fact]
    public async Task RejectedScript_IsNoResponseNotAnError()
    {
        var fetcher = Fetcher();

        var response = await fetcher.FetchCoreAsync(
            _ => Task.FromException(new InvalidOperationException("document is being replaced")),
            _ => "script", CancellationToken.None);

        Assert.Equal(ConsoleResponse.NoResponse, response);
        Assert.Equal(0, fetcher.PendingCount);
    }

    [Fact]
    public async Task CancelledRead_Throws()
    {
        var fetcher = Fetcher();
        using var cts = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fetcher.FetchCoreAsync(
            _ => { cts.Cancel(); return Task.CompletedTask; }, _ => "script", cts.Token));
        Assert.Equal(0, fetcher.PendingCount);
    }

    [Fact]
    public async Task AbandonPending_EndsWaitingRequests()
    {
        var fetcher = Fetcher(TimeSpan.FromMinutes(1));
        var fetch = fetcher.FetchCoreAsync(_ => Task.CompletedTask, _ => "script", CancellationToken.None);
        Assert.Equal(1, fetcher.PendingCount);

        fetcher.AbandonPending();

        Assert.Equal(ConsoleResponse.NoResponse, await fetch.WaitAsync(TimeSpan.FromSeconds(5)));
    }
}
