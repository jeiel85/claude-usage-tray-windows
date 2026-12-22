using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace ClaudeUsageTray.Services.Mobile;

/// <summary>
/// Tailscale 경로로 나가는 연결(<c>docs/DECISIONS.md</c> D-5). 이 경로는 WireGuard 가 암호화한다는 전제로 평문 HTTP 에 Bearer 토큰을
/// 싣는다. 그런데 Tailscale 이 꺼져 있거나 그 주소가 이 tailnet 에 없으면 Windows 는 100.64.0.0/10 도 기본 게이트웨이(지금 붙은
/// Wi-Fi)로 보내고, <c>*.ts.net</c> 이름은 그 네트워크의 DNS 가 답한다 — 낯선 Wi-Fi 가 상대 PC 행세를 하며 토큰을 받아 낼 수 있다.
/// 그래서 이름은 tailnet 주소로 풀릴 때만 쓰고, 소켓을 이 PC 의 Tailscale 주소에 묶어 다른 어댑터로는 나가지 못하게 한다.
/// </summary>
internal static class TailnetConnection
{
    /// <summary>
    /// Input : 접속 대상, 이 PC 의 Tailscale 주소를 찾는 함수, 이름 풀이 함수(둘 다 테스트가 바꿔 끼운다)
    /// Output: Tailscale 어댑터로 연결된 스트림. Tailscale 이 꺼져 있거나 tailnet 주소가 아니면 보내지 않고 예외
    /// </summary>
    public static async ValueTask<Stream> ConnectAsync(
        DnsEndPoint target,
        Func<IReadOnlyList<IPAddress>> localAddresses,
        Func<string, CancellationToken, Task<IPAddress[]>> resolve,
        CancellationToken ct)
    {
        var local = localAddresses().FirstOrDefault()
            ?? throw new HttpRequestException("Tailscale is not connected on this PC.");

        var resolved = IPAddress.TryParse(target.Host, out var literal) ? [literal] : await resolve(target.Host, ct);
        var remotes = resolved.Where(MobileNetwork.IsTailnetV4).ToList();
        if (remotes.Count == 0)
            throw new HttpRequestException($"'{target.Host}' is not a Tailscale address.");

        Exception? last = null;
        foreach (var remote in remotes)
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                socket.Bind(new IPEndPoint(local, 0));
                await socket.ConnectAsync(new IPEndPoint(remote, target.Port), ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException)
            {
                socket.Dispose();
                if (ct.IsCancellationRequested) throw;
                last = ex;
            }
        }
        throw new HttpRequestException($"Could not reach '{target.Host}' over Tailscale: {last?.Message}", last);
    }
}
