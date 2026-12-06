using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using ClaudeUsageTray.Services.Mobile;
using Xunit;

namespace ClaudeUsageTray.Tests.Services.Mobile;

/// <summary>
/// 푸시 발송이 시스템 프록시를 거칠 때(#344): 사설 IP 의 사내 프록시 자체는 허용하고, 목적지는 여전히 공인 IP 만.
/// 루프백에 가짜 프록시를 띄워 실제 <c>SocketsHttpHandler</c> 경로(<c>ConnectCallback</c>)를 지난다 — 외부 네트워크 없음
/// (목적지는 IP 리터럴이라 DNS 를 부르지 않고, 가짜 프록시는 CONNECT 를 받은 뒤 거절한다).
/// </summary>
public class PushProxyTests
{
    [Fact]
    public async Task PrivateProxy_IsAllowed_ForPublicDestination()
    {
        using var proxy = new FakeProxy();
        using var client = MobileLinkService.CreatePushHttpClient(new WebProxy(proxy.Uri) { BypassProxyOnLocal = false });

        // 가짜 프록시가 403 으로 거절하므로 요청 자체는 실패한다 — 보려는 것은 프록시까지 연결이 갔는가다.
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => client.PostAsync("https://8.8.8.8/push", new ByteArrayContent([1])));

        var line = await proxy.FirstLine.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.StartsWith("CONNECT 8.8.8.8:443 ", line, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://10.1.2.3/push")]
    [InlineData("https://192.168.0.7/push")]
    [InlineData("https://169.254.169.254/latest/meta-data")]
    public async Task PrivateDestination_IsBlocked_EvenThroughProxy(string endpoint)
    {
        using var proxy = new FakeProxy();
        using var client = MobileLinkService.CreatePushHttpClient(new WebProxy(proxy.Uri) { BypassProxyOnLocal = false });

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.PostAsync(endpoint, new ByteArrayContent([1])));

        Assert.Contains("non-public", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(proxy.Accepted, "the proxy must not be contacted for a private destination");
    }

    [Fact]
    public async Task WithoutProxy_PrivateDestination_StillBlocked()
    {
        using var client = MobileLinkService.CreatePushHttpClient(new WebProxy()); // 프록시 주소 없음 = 직접 연결
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.PostAsync("https://10.1.2.3/push", new ByteArrayContent([1])));
        Assert.Contains("non-public", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProxiedDestination_OnlyForTheConfiguredProxy()
    {
        var proxy = new WebProxy("http://10.0.0.8:3128");
        static HttpRequestMessage Tunnel(string proxyUri, string authority)
        {
            var m = new HttpRequestMessage(HttpMethod.Connect, proxyUri);
            m.Headers.Host = authority;
            return m;
        }

        // https 는 CONNECT 터널: 처리기가 만든 요청의 Host 헤더가 목적지다.
        var tunnel = Tunnel("http://10.0.0.8:3128", "push.example.com:443");
        Assert.Equal("push.example.com", MobileLinkService.ProxiedDestination(tunnel, new DnsEndPoint("10.0.0.8", 3128), proxy)?.Host);
        // 같은 프록시 호스트라도 포트가 다르면, 또는 다른 사설 주소면 프록시로 보지 않는다(직접 연결 규칙 → 거부).
        Assert.Null(MobileLinkService.ProxiedDestination(tunnel, new DnsEndPoint("10.0.0.8", 8080), proxy));
        Assert.Null(MobileLinkService.ProxiedDestination(tunnel, new DnsEndPoint("10.0.0.9", 3128), proxy));
        // 프록시가 없거나 목적지가 우회 목록에 있으면 프록시 홉이 아니다.
        Assert.Null(MobileLinkService.ProxiedDestination(tunnel, new DnsEndPoint("10.0.0.8", 3128), null));
        var bypassing = new WebProxy("http://10.0.0.8:3128", false, [@"push\.example\.com"]);
        Assert.Null(MobileLinkService.ProxiedDestination(tunnel, new DnsEndPoint("10.0.0.8", 3128), bypassing));
        // Host 가 없는 CONNECT 는 목적지를 알 수 없다.
        Assert.Null(MobileLinkService.ProxiedDestination(new HttpRequestMessage(HttpMethod.Connect, "http://10.0.0.8:3128"),
            new DnsEndPoint("10.0.0.8", 3128), proxy));

        // 터널이 아닌 요청(평문 프록시): 요청 URI 가 목적지. 목적지 자신에게 가는 연결은 프록시가 있어도 직접 연결이다.
        var plain = new HttpRequestMessage(HttpMethod.Post, "https://push.example.com/up123");
        Assert.Equal("push.example.com", MobileLinkService.ProxiedDestination(plain, new DnsEndPoint("10.0.0.8", 3128), proxy)?.Host);
        Assert.Null(MobileLinkService.ProxiedDestination(plain, new DnsEndPoint("push.example.com", 443), proxy));
    }

    /// <summary>루프백의 HTTP 프록시 흉내: 첫 연결의 첫 줄(CONNECT …)을 기록하고 403 으로 닫는다.</summary>
    private sealed class FakeProxy : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly TaskCompletionSource<string> _firstLine = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _accepted;

        public FakeProxy()
        {
            _listener.Start();
            _ = AcceptAsync();
        }

        public Uri Uri => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");
        public Task<string> FirstLine => _firstLine.Task;
        public bool Accepted => _accepted;

        private async Task AcceptAsync()
        {
            try
            {
                using var client = await _listener.AcceptTcpClientAsync();
                _accepted = true;
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                _firstLine.TrySetResult(await reader.ReadLineAsync() ?? "");
                var reply = Encoding.ASCII.GetBytes("HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(reply);
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException or IOException)
            {
                _firstLine.TrySetException(ex);
            }
        }

        public void Dispose() => _listener.Stop();
    }
}
