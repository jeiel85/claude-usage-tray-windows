using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services.Mobile;

/// <summary>
/// 휴대폰 연동 한 덩어리(사용량 피드 + 기기 저장소 + 페어링 + 서버). MainViewModel 은 이것 하나만 알면 된다.
/// 기기 저장소는 처음 켤 때 만든다 — 기능을 쓰지 않는 PC 에 <c>mobile\state.json</c> 이 생기지 않게.
/// </summary>
public sealed class MobileLinkService : IDisposable, IAppPushSender
{
    private static readonly HttpClient PushHttp = CreatePushHttpClient();

    /// <summary>
    /// 푸시 발송용 HttpClient(#340): 자동 리다이렉트를 끄고, DNS 해석 뒤 실제 접속 대상 IP 가 공인 IP 일 때만
    /// 연결한다(사설망·루프백 SSRF 및 DNS Rebinding 차단).
    /// 시스템 프록시를 거칠 때(#344)는 <c>ConnectCallback</c> 의 접속 대상이 프록시라, 프록시 주소를 공인 IP 로 검사하면
    /// 사내 프록시(10.x 등) 뒤의 PC 는 모든 푸시가 막힌다. 그래서 접속 대상이 이 요청에 설정된 프록시와 정확히 같을 때만
    /// 프록시 자체는 허용하고, 대신 실제 목적지 호스트(CONNECT 의 Host)를 같은 규칙으로 검사한다 — 목적지가 사설 IP 로 풀리거나
    /// 이 PC 에서 이름을 풀 수 없으면 프록시에 연결하지 않는다(검사를 건너뛰지 않음). 프록시는 사용자가 OS 에 정한 것이라
    /// 휴대폰이 보낸 주소로 바꿀 수 없다. <paramref name="proxy"/> 는 테스트용이며 null 이면 시스템 프록시다.
    /// </summary>
    internal static HttpClient CreatePushHttpClient(IWebProxy? proxy = null)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            ConnectCallback = async (context, ct) =>
            {
                var destination = ProxiedDestination(context.InitialRequestMessage, context.DnsEndPoint, proxy ?? HttpClient.DefaultProxy);
                // 검사한 주소로만 연결한다 — 다시 풀면 그 사이 DNS 가 바뀔 수 있다(Rebinding).
                var checkHost = destination?.DnsSafeHost ?? context.DnsEndPoint.Host;
                var checkedAddresses = await Dns.GetHostAddressesAsync(checkHost, ct);
                if (checkedAddresses.Length == 0 || checkedAddresses.Any(a => !MobileNetwork.IsPublicAddress(a)))
                    throw new HttpRequestException($"Blocked non-public push endpoint host '{checkHost}'.");
                var addresses = destination is null ? checkedAddresses : await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);

                Exception? last = null;
                foreach (var ip in addresses)
                {
                    var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                    try
                    {
                        await socket.ConnectAsync(new IPEndPoint(ip, context.DnsEndPoint.Port), ct);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch (Exception ex) when (ex is SocketException or OperationCanceledException)
                    {
                        socket.Dispose();
                        if (ct.IsCancellationRequested) throw;
                        last = ex;
                    }
                }
                throw last ?? new HttpRequestException($"Could not connect to '{context.DnsEndPoint.Host}'.");
            },
        };
        if (proxy is not null) handler.Proxy = proxy;
        return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
    }

    /// <summary>
    /// 이 연결이 목적지가 아니라 그 목적지에 설정된 프록시로 가는 것이면 실제 목적지, 아니면 null(#344).
    /// https 요청은 프록시에 CONNECT 터널을 여는데, 이때 <c>ConnectCallback</c> 이 받는 요청은 처리기가 만든
    /// <c>CONNECT &lt;프록시 URI&gt;</c> 이고 목적지는 Host 헤더("호스트:포트")에 있다. 목적지 자신에게 가는 연결,
    /// 프록시를 우회하는 목적지, 설정된 프록시와 호스트·포트가 다른 연결은 모두 null — 직접 연결 규칙(더 엄격)으로 검사한다.
    /// </summary>
    internal static Uri? ProxiedDestination(HttpRequestMessage initial, DnsEndPoint connectTo, IWebProxy? proxy)
    {
        Uri? destination;
        if (initial.Method == HttpMethod.Connect)
        {
            if (initial.Headers.Host is not { Length: > 0 } authority
                || !Uri.TryCreate("https://" + authority + "/", UriKind.Absolute, out destination))
                return null;
        }
        else
        {
            destination = initial.RequestUri;
        }
        if (destination is null || (SameHost(connectTo.Host, destination.IdnHost) && connectTo.Port == destination.Port)) return null;
        if (proxy is null || proxy.IsBypassed(destination)) return null;
        var proxyUri = proxy.GetProxy(destination);
        return proxyUri is not null && SameHost(connectTo.Host, proxyUri.IdnHost) && connectTo.Port == proxyUri.Port
            ? destination
            : null;
    }

    private static bool SameHost(string a, string b) =>
        string.Equals(a.Trim('[', ']'), b.Trim('[', ']'), StringComparison.OrdinalIgnoreCase);

    private readonly object _gate = new();
    private readonly Func<MobileDeviceStore> _storeFactory;
    private MobileDeviceStore? _store;
    private PairingService? _pairing;
    private MobileApiServer? _server;
    private AppPushSender? _push;
    private EndpointAnnouncer? _announcer;
    private bool _enabled;

    /// <summary>Cloudflare Tunnel 커넥터(#225). 설정에서 켰을 때만 cloudflared 를 띄운다.</summary>
    public CloudflareTunnel Tunnel { get; }

    public MobileUsageFeed Feed { get; } = new();

    /// <summary>PC 직접 동기화(#223)의 공유 표 — 이 PC 가 아는 모든 PC 의 최신 스냅샷.</summary>
    public PeerSyncHub PeerSync { get; } = new();

    private readonly Lazy<SyncPeerStore> _peerStore;
    private PeerSyncClient? _peerClient;

    /// <summary>서버 상태나 기기 목록이 바뀌면 알린다(설정 창·연결 창 갱신용, 스레드풀에서 올 수 있다).</summary>
    public event Action? Changed;

    public MobileLinkService(Func<MobileDeviceStore>? storeFactory = null, Func<SyncPeerStore>? peerStoreFactory = null,
        CloudflareTunnel? tunnel = null)
    {
        _storeFactory = storeFactory ?? (() => new MobileDeviceStore());
        _peerStore = new Lazy<SyncPeerStore>(peerStoreFactory ?? (() => new SyncPeerStore()));
        Tunnel = tunnel ?? new CloudflareTunnel();
        // 터널 주소가 바뀌면(열림·Quick Tunnel 새 주소·닫힘) 서버의 경로 목록이 바뀐 것이다 — 연결 창이 QR 을 새로 만들게.
        Tunnel.Changed += () =>
        {
            Server?.NotifyEndpointsChanged();
            Changed?.Invoke();
        };
    }

    /// <summary>
    /// PC 직접 동기화가 쓰이고 있는가: 이 PC 가 연결해 둔 PC 가 있거나, 다른 PC 가 이 PC 에 연결해 두었거나,
    /// 이미 다른 PC 의 값을 받았다. 아니면 MainViewModel 은 예전처럼 동기화를 건너뛴다.
    /// </summary>
    public bool IsPeerSyncActive =>
        _peerStore.Value.All().Count > 0
        || (Devices?.List().Any(d => d.Kind == MobileDeviceKind.Pc) ?? false)
        || PeerSync.RemoteDeviceCount > 0;

    /// <summary>동기화 코드로 연결한 PC 목록과 연결 상태.</summary>
    public PeerSyncClient Peers
    {
        get
        {
            lock (_gate)
            {
                if (_peerClient is not null) return _peerClient;
                _peerClient = new PeerSyncClient(PeerSync, _peerStore.Value, () => EnsureStore().PcId);
                _peerClient.Changed += () => Changed?.Invoke();
                return _peerClient;
            }
        }
    }

    /// <summary>
    /// 다른 PC 에 붙일 동기화 코드. 휴대폰 QR 과 같은 일회용 오퍼라, 서버가 꺼져 있거나 열린 경로가 없으면 null.
    /// </summary>
    public string? CreateSyncCode() => Server?.CreateOffer() is { } offer ? PairingLink.Build(offer) : null;

    private MobileDeviceStore EnsureStore()
    {
        lock (_gate)
        {
            _store ??= _storeFactory();
            return _store;
        }
    }

    public MobileApiServer? Server
    {
        get
        {
            lock (_gate) return _server;
        }
    }

    public MobileDeviceStore? Devices
    {
        get
        {
            lock (_gate) return _store;
        }
    }

    /// <summary>
    /// Input : 저장된 설정
    /// Output: 없음
    /// 핵심 로직: 꺼져 있으면 서버만 멈추고 기기 목록은 지우지 않는다 — 잠깐 껐다 켜도 휴대폰을 다시 페어링하지 않게.
    ///           LAN·Tailscale·Cloudflare 모두 꺼져 있으면 열 경로가 없으므로 꺼진 것으로 본다.
    ///           Cloudflare 는 휴대폰 연동이 켜져 있을 때만 띄운다 — 끈 기능이 뒤에서 인터넷 경로를 열어 두지 않게.
    /// </summary>
    public void Apply(NotificationSettings settings)
    {
        var wanted = settings.MobileEnabled
            && (settings.MobileLan || settings.MobileTailscale || settings.MobileBindLoopback || settings.MobileCloudflare);
        lock (_gate) _enabled = wanted;
        // 연결해 둔 PC 와의 동기화는 이 PC 의 포트를 열지 않아도 된다(이 PC 가 여는 쪽) — 기능 토글과 무관하게 이어 간다.
        Peers.Reconcile();
        if (!wanted)
        {
            Tunnel.Stop();
            Announcer()?.Stop();
            Server?.Stop();
            Changed?.Invoke();
            return;
        }

        var port = NormalizePort(settings.MobilePort);
        var server = EnsureServer();
        server.Start(new MobileServerOptions(
            port,
            settings.MobileLan,
            settings.MobileTailscale,
            settings.MobileBindLoopback,
            settings.MobileCloudflare));
        if (settings.MobileCloudflare)
            Tunnel.Start(new CloudflareTunnelOptions(
                port,
                MobileSecret.Unprotect(settings.MobileCloudflareTokenProtected),
                settings.MobileCloudflareHostname,
                string.IsNullOrWhiteSpace(settings.MobileCloudflaredPath) ? null : settings.MobileCloudflaredPath.Trim()));
        else
            Tunnel.Stop();
        Announcer()?.Start();
        Changed?.Invoke();
    }

    private EndpointAnnouncer? Announcer()
    {
        lock (_gate) return _announcer;
    }

    /// <summary>표시 중인 페어링 코드를 버린다(연결 창을 닫을 때).</summary>
    public void CancelPairing()
    {
        PairingService? pairing;
        lock (_gate) pairing = _pairing;
        pairing?.Cancel();
    }

    public static int NormalizePort(int port) => port is >= 1024 and <= 65535 ? port : MobileProtocol.DefaultPort;

    private MobileApiServer EnsureServer()
    {
        lock (_gate)
        {
            if (_server is not null) return _server;
            _store ??= _storeFactory();
            _pairing = new PairingService(_store);
            _server = new MobileApiServer(Feed, _store, _pairing, sync: PeerSync);
            _push = new AppPushSender(_store, PushHttp, pcName: null);
            _server.TunnelEndpoint = Tunnel.Endpoint;
            var server = _server;
            var push = _push;
            _announcer = new EndpointAnnouncer(server.Endpoints, push.EndpointTargetIds, push.SendEndpointsAsync);
            _store.Changed += () => Changed?.Invoke();
            _server.StatusChanged += () => Changed?.Invoke();
            return _server;
        }
    }

    /// <summary>
    /// provider 한 개의 최신 사용량을 피드에 넣는다. 서버가 꺼져 있어도 넣어 둔다 — 켜는 순간 휴대폰이 곧바로
    /// 마지막 값을 받게(다음 갱신 주기까지 빈 화면을 보지 않게).
    /// </summary>
    public void Publish(
        string provider,
        string? accountKey,
        string accountLabel,
        UsageSyncQuotaSnapshot? quota,
        UsageSyncLocalTotals? today,
        string errorKind)
    {
        Feed.Publish(new MobileFeedEntry(
            provider,
            accountKey,
            accountLabel ?? "",
            DateTimeOffset.UtcNow,
            errorKind ?? "",
            quota,
            today is { HasData: true }
                ? new MobileTodayTotals(
                    DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    today.InputTokens, today.OutputTokens, today.CacheReadTokens,
                    today.CacheWriteTokens, today.SessionCount, today.RequestCount)
                : null));
    }

    /// <summary>
    /// 앱 푸시를 받을 휴대폰이 있는가. 휴대폰 연동을 끈 PC 는 구독이 남아 있어도 보내지 않는다 —
    /// 사용자가 끈 기능이 뒤에서 계속 휴대폰으로 데이터를 내보내지 않게.
    /// </summary>
    public bool HasTargets
    {
        get
        {
            lock (_gate) return _enabled && _push?.HasTargets == true;
        }
    }

    public async Task<AppPushResult> SendAsync(
        string category, string title, string? body, int ntfyPriority, string? eventKey, TimeSpan eventTolerance,
        string? clickUrl, PushAccount? account = null, PushDetail? detail = null, CancellationToken ct = default)
    {
        AppPushSender? push;
        lock (_gate) push = _enabled ? _push : null;
        if (push is null) return AppPushResult.NoTargets;
        return await push.SendAsync(push.Build(category, title, body, ntfyPriority, eventKey, eventTolerance, clickUrl, account, detail), ct);
    }

    public void Dispose()
    {
        _peerClient?.Dispose();
        Announcer()?.Dispose();
        Tunnel.Dispose();
        Server?.Dispose();
    }
}
