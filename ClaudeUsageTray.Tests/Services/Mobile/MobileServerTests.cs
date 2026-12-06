using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services.Mobile;
using Xunit;

namespace ClaudeUsageTray.Tests.Services.Mobile;

/// <summary>
/// 페어링 규칙과 휴대폰 API(#220)를 루프백 소켓으로 끝까지 확인한다 — QR 코드 → 토큰 → REST → WebSocket → 해제.
/// </summary>
public class MobileServerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"cut-mobile-tests-{Guid.NewGuid():N}");

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private sealed class FakeTime(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void PairingCodeIsSingleUseAndExpires()
    {
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var store = new MobileDeviceStore(_dir, time);
        var pairing = new PairingService(store, time);

        var (code, _) = pairing.Begin();
        var first = pairing.TryPair(code, "Pixel", "Google Pixel 9");
        Assert.Equal(PairOutcome.Paired, first.Outcome);
        Assert.NotNull(store.Authenticate(first.Token!));
        Assert.Equal(PairOutcome.InvalidCode, pairing.TryPair(code, "Pixel", null).Outcome);

        var (late, _) = pairing.Begin();
        time.Now += PairingService.CodeLifetime + TimeSpan.FromSeconds(1);
        Assert.Equal(PairOutcome.Expired, pairing.TryPair(late, "Pixel", null).Outcome);
    }

    [Fact]
    public void PairingExpiryIsWholeSeconds()
    {
        // 소수초는 QR 에 자리만 차지한다(#253). 잘라 낸 만큼(1초 미만) 수명이 짧아질 뿐 늘지는 않는다.
        var time = new FakeTime(MobileProtocolFixtures.Now.AddTicks(1_234_567));
        var pairing = new PairingService(new MobileDeviceStore(_dir, time), time);
        var (_, expiresAt) = pairing.Begin();
        Assert.Equal(0, expiresAt.Ticks % TimeSpan.TicksPerSecond);
        Assert.Equal(MobileProtocolFixtures.Now + PairingService.CodeLifetime, expiresAt);
    }

    [Fact]
    public void RepeatedWrongCodesLockPairing()
    {
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var pairing = new PairingService(new MobileDeviceStore(_dir, time), time);
        var (code, _) = pairing.Begin();
        for (var i = 0; i < PairingService.MaxFailures; i++)
            Assert.Equal(PairOutcome.InvalidCode, pairing.TryPair("wrong", null, null).Outcome);
        Assert.Equal(PairOutcome.Locked, pairing.TryPair(code, null, null).Outcome);

        // 잠금 창이 지나면 다시 받는다. 잠금 창과 코드 수명이 같아 옛 코드는 이미 만료됐으므로 새 QR 로 확인한다.
        time.Now += PairingService.FailureWindow + TimeSpan.FromSeconds(1);
        var (fresh, _) = pairing.Begin();
        Assert.Equal(PairOutcome.Paired, pairing.TryPair(fresh, null, null).Outcome);
    }

    [Fact]
    public void WrongCodesSentWhileNoQrIsShownDoNotLockTheNextQr()
    {
        // Cloudflare 경로를 켜면 인터넷의 누구나 /pair 를 부를 수 있다(#290). QR 을 띄우기 전에 보낸 틀린 코드가
        // 사용자가 띄울 QR 을 막으면 안 된다.
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var pairing = new PairingService(new MobileDeviceStore(_dir, time), time);
        for (var i = 0; i < PairingService.MaxFailures * 2; i++)
            Assert.Equal(PairOutcome.InvalidCode, pairing.TryPair("wrong", null, null).Outcome);

        // 만료된 QR 도 떠 있지 않은 것과 같다.
        pairing.Begin();
        time.Now += PairingService.CodeLifetime + TimeSpan.FromSeconds(1);
        for (var i = 0; i < PairingService.MaxFailures * 2; i++)
            Assert.Equal(PairOutcome.InvalidCode, pairing.TryPair("wrong", null, null).Outcome);

        var (code, _) = pairing.Begin();
        Assert.Equal(PairOutcome.Paired, pairing.TryPair(code, null, null).Outcome);
    }

    [Fact]
    public void ANewQrStartsAFreshFailureCount()
    {
        // 떠 있는 QR 을 틀린 코드로 잠가도, 사용자가 새 QR 을 만들면 바로 연결할 수 있다(잠금은 코드마다).
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var pairing = new PairingService(new MobileDeviceStore(_dir, time), time);
        var (locked, _) = pairing.Begin();
        for (var i = 0; i < PairingService.MaxFailures; i++)
            pairing.TryPair("wrong", null, null);
        Assert.Equal(PairOutcome.Locked, pairing.TryPair(locked, null, null).Outcome);

        var (fresh, _) = pairing.Begin();
        Assert.Equal(PairOutcome.Paired, pairing.TryPair(fresh, null, null).Outcome);
    }

    [Fact]
    public void StoreKeepsOnlyTokenHashesAndSurvivesCorruptFile()
    {
        var store = new MobileDeviceStore(_dir);
        var pairing = new PairingService(store);
        var (code, _) = pairing.Begin();
        var token = pairing.TryPair(code, "Galaxy", null).Token!;
        var file = File.ReadAllText(Path.Combine(_dir, "state.json"));
        Assert.DoesNotContain(token, file);
        Assert.Contains(PairingService.HashToken(token), file);

        // 다시 읽어도 같은 PC·기기.
        var reloaded = new MobileDeviceStore(_dir);
        Assert.Equal(store.PcId, reloaded.PcId);
        Assert.NotNull(reloaded.Authenticate(token));

        // 깨진 파일은 보존하고 빈 상태로 시작한다(트레이를 멈추지 않는다).
        File.WriteAllText(Path.Combine(_dir, "state.json"), "{ not json");
        var fresh = new MobileDeviceStore(_dir);
        Assert.Empty(fresh.List());
        Assert.Matches("^[0-9a-f]{32}$", fresh.PcId);
        Assert.NotEmpty(Directory.GetFiles(_dir, "state.json.corrupt-*"));
    }

    [Fact]
    public void FeedHashesAccountKeysAndDropsOldEntries()
    {
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var feed = new MobileUsageFeed(time);
        feed.Publish(new MobileFeedEntry("codex", "acct|user", "", time.Now, "", null, null));
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "", null, null));

        var current = feed.Current("pc-a");
        Assert.Equal(["claude", "codex"], current.Select(c => c.Provider));
        Assert.DoesNotContain(current, c => c.AccountHash.Contains("acct"));
        Assert.Equal(MobileAccountHash.For("claude", "org|acct", "pc-a").Hash, current[0].AccountHash);

        time.Now += MobileUsageFeed.MaxAge + TimeSpan.FromMinutes(1);
        Assert.Empty(feed.Current("pc-a"));
    }

    [Fact]
    public void FeedKeepsLastGoodQuotaWhenARefreshFails()
    {
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var feed = new MobileUsageFeed(time);
        var good = new UsageSyncQuotaSnapshot { HasData = true, ObservedAtUtc = time.Now, ShortUsagePercent = 0.4 };
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "", good, null));

        // 다음 조회가 레이트 리밋으로 실패: 오류 종류는 새 값, 쿼터는 직전 성공값과 그 관측 시각.
        time.Now += TimeSpan.FromMinutes(5);
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "rate_limited", null, null));
        var kept = feed.Current("pc-a").Single();
        Assert.Equal("rate_limited", kept.ErrorKind);
        Assert.Equal(time.Now, kept.ObservedAt);
        Assert.Equal(0.4, kept.Quota!.ShortUsagePercent);
        Assert.Equal(good.ObservedAtUtc, kept.Quota.ObservedAtUtc);

        // 계정이 바뀌었으면 잇지 않는다.
        feed.Publish(new MobileFeedEntry("claude", "org|other", "Other", time.Now, "", null, null));
        Assert.Null(feed.Current("pc-a").Single().Quota);

        // Claude·Codex 쿼터처럼 관측 시각 없이 와도, 처음 받은 시각을 지키고 실패가 이어져도 늘리지 않는다.
        var unstamped = new UsageSyncQuotaSnapshot { HasData = true, ShortUsagePercent = 0.3 };
        var firstSeen = time.Now;
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", firstSeen, "", unstamped, null));
        for (var i = 0; i < 3; i++)
        {
            time.Now += TimeSpan.FromHours(1);
            feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "rate_limited", null, null));
            Assert.Equal(firstSeen, feed.Current("pc-a").Single().Quota!.ObservedAtUtc);
        }
        time.Now = firstSeen + MobileUsageFeed.MaxAge + TimeSpan.FromMinutes(1);
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "rate_limited", null, null));
        Assert.Null(feed.Current("pc-a").Single().Quota); // 실패를 이어 가도 6시간을 넘기면 끊긴다

        // 너무 오래된 쿼터도 잇지 않는다.
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "", good, null));
        time.Now = good.ObservedAtUtc!.Value + MobileUsageFeed.MaxAge + TimeSpan.FromMinutes(1);
        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", time.Now, "api_failed", null, null));
        Assert.Null(feed.Current("pc-a").Single().Quota);
    }

    [Fact]
    public async Task PairThenReadUsageAndLiveThenRevoke()
    {
        var store = new MobileDeviceStore(_dir);
        var pairing = new PairingService(store);
        var feed = new MobileUsageFeed();
        using var server = new MobileApiServer(feed, store, pairing, () => "TEST-PC");
        var port = FreePort();
        server.Start(new MobileServerOptions(port, Lan: false, Tailscale: false, BindLoopback: true));
        await WaitUntil(() => server.Status().Listening);

        var offer = server.CreateOffer();
        Assert.NotNull(offer);
        Assert.Contains(offer!.Endpoints, e => e.Transport == MobileTransport.Loopback && e.Port == port);

        using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };

        // /info 도 토큰이 있어야 한다(#290) — 인증 없이 열린 것은 /pair 뿐이다.
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/v1/info")).StatusCode);

        var wrong = await http.PostAsync("/api/v1/pair", Json(new { code = "nope", deviceName = "x" }));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var paired = await http.PostAsync("/api/v1/pair", Json(new { code = offer.Code, deviceName = "Pixel", deviceModel = "P9" }));
        Assert.Equal(HttpStatusCode.OK, paired.StatusCode);
        var pairBody = JsonDocument.Parse(await paired.Content.ReadAsStringAsync()).RootElement;
        var token = pairBody.GetProperty("token").GetString()!;
        Assert.Equal(store.PcId, pairBody.GetProperty("pcId").GetString());

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/v1/usage")).StatusCode);

        using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/info"))
        {
            req.Headers.Authorization = new("Bearer", token);
            var info = JsonDocument.Parse(await (await http.SendAsync(req)).Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("TEST-PC", info.GetProperty("pcName").GetString());
        }

        feed.Publish(new MobileFeedEntry("claude", "org|acct", "Me", DateTimeOffset.UtcNow, "",
            new UsageSyncQuotaSnapshot { HasData = true, ShortUsagePercent = 0.5 }, null));
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/usage"))
        {
            req.Headers.Authorization = new("Bearer", token);
            var usage = JsonDocument.Parse(await (await http.SendAsync(req)).Content.ReadAsStringAsync()).RootElement;
            var claude = usage.GetProperty("providers")[0];
            Assert.Equal("claude", claude.GetProperty("provider").GetString());
            Assert.Equal(0.5, claude.GetProperty("quota").GetProperty("shortUsagePercent").GetDouble());
        }

        using var ws = new ClientWebSocket();
        ws.Options.SetRequestHeader("Authorization", $"Bearer {token}");
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/api/v1/live"), CancellationToken.None);
        var first = await ReceiveText(ws);
        Assert.Contains("\"claude\"", first);

        // 사용량이 바뀌면 곧바로 다음 프레임이 온다.
        feed.Publish(new MobileFeedEntry("codex", "a|u", "", DateTimeOffset.UtcNow, "", null, null));
        var second = await ReceiveText(ws);
        Assert.Contains("\"codex\"", second);

        // 트레이에서 해제하면 다음 전송 전에 1008 revoked 로 끊긴다.
        var deviceId = pairBody.GetProperty("deviceId").GetString()!;
        Assert.True(store.Revoke(deviceId));
        feed.Publish(new MobileFeedEntry("codex", "a|u", "", DateTimeOffset.UtcNow, "", null, null));
        var buffer = new byte[4096];
        WebSocketReceiveResult result;
        using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            result = await ws.ReceiveAsync(buffer, cts.Token);
        Assert.Equal(WebSocketMessageType.Close, result.MessageType);
        Assert.Equal(WebSocketCloseStatus.PolicyViolation, ws.CloseStatus);
        Assert.Equal(MobileApiServer.RevokedCloseReason, ws.CloseStatusDescription);
    }

    /// <summary>
    /// 휴대폰이 자기 쪽에서 PC 를 지우면 <c>DELETE /api/v1/pair</c> 로 PC 목록에서도 빠진다(#285) —
    /// 그 기기 자신만 지우고(다른 휴대폰은 그대로), 토큰 없이는 401, 지운 뒤에는 그 토큰이 더 통하지 않는다.
    /// </summary>
    [Fact]
    public void PhoneUnpairsItselfAndOnlyItself()
    {
        var store = new MobileDeviceStore(_dir);
        var pairing = new PairingService(store);
        using var server = new MobileApiServer(new MobileUsageFeed(), store, pairing, () => "TEST-PC");
        string PairOne(string name) => pairing.TryPair(pairing.Begin().Code, name, "SM-S921N").Token!;
        var oldToken = PairOne("Galaxy");
        var newToken = PairOne("Galaxy");
        Assert.Equal(2, store.List().Count);

        HttpRequestHead Delete(string? token)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (token is not null) headers["Authorization"] = $"Bearer {token}";
            return new("DELETE", "/api/v1/pair", headers);
        }

        Assert.Equal(401, server.HandleRest(Delete(null), null).Status);
        Assert.Equal(401, server.HandleRest(Delete("not-a-token"), null).Status);

        var (status, json) = server.HandleRest(Delete(oldToken), null);
        Assert.Equal(200, status);
        var body = JsonDocument.Parse(json).RootElement;
        Assert.False(body.GetProperty("paired").GetBoolean());
        var remaining = store.List().Single();
        Assert.NotEqual(remaining.DeviceId, body.GetProperty("deviceId").GetString());
        Assert.NotNull(store.Authenticate(newToken));
        Assert.Null(store.Authenticate(oldToken));
        Assert.Equal(401, server.HandleRest(Delete(oldToken), null).Status); // 두 번째는 이미 없다

        // 다른 메서드는 여전히 405(페어링은 POST, 해제는 DELETE 만).
        Assert.Equal(405, server.HandleRest(new HttpRequestHead("GET", "/api/v1/pair", new Dictionary<string, string>()), null).Status);
    }

    /// <summary>
    /// 서버를 멈추면(연동 끄기·포트 변경) 열려 있던 실시간 소켓도 곧바로 닫혀야 한다(#274) — 남아 있으면 상대가
    /// 옛 서버와 계속 통신하거나 재연결이 늦는다.
    /// </summary>
    [Fact]
    public async Task Stop_ClosesOpenLiveSocketsRightAway()
    {
        var store = new MobileDeviceStore(_dir);
        var pairing = new PairingService(store);
        using var server = new MobileApiServer(new MobileUsageFeed(), store, pairing, () => "TEST-PC");
        var port = FreePort();
        server.Start(new MobileServerOptions(port, Lan: false, Tailscale: false, BindLoopback: true));
        await WaitUntil(() => server.Status().Listening);
        var token = pairing.TryPair(pairing.Begin().Code, "Pixel", "P9").Token!;

        using var ws = new ClientWebSocket();
        ws.Options.SetRequestHeader("Authorization", $"Bearer {token}");
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/api/v1/live"), CancellationToken.None);
        await ReceiveText(ws);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        server.Stop();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            var result = await ws.ReceiveAsync(new byte[4096], cts.Token);
            Assert.Equal(WebSocketMessageType.Close, result.MessageType);
        }
        catch (WebSocketException)
        {
            // 닫기 프레임 없이 TCP 가 끊겨도 "닫힘" 이다.
        }
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"socket stayed open {watch.Elapsed.TotalSeconds:F1}s after Stop()");
    }

    /// <summary>
    /// 사용량이 그대로여도 이름이 바뀌어 <see cref="MobileUsageFeed.Touch"/> 를 부르면 실시간 소켓이 곧바로 새 이름을 보낸다(#274).
    /// </summary>
    [Fact]
    public async Task Touch_SendsTheNewPcNameWithoutWaitingForTheHeartbeat()
    {
        var store = new MobileDeviceStore(_dir);
        var pairing = new PairingService(store);
        var feed = new MobileUsageFeed();
        var name = "Old name";
        using var server = new MobileApiServer(feed, store, pairing, () => name);
        var port = FreePort();
        server.Start(new MobileServerOptions(port, Lan: false, Tailscale: false, BindLoopback: true));
        await WaitUntil(() => server.Status().Listening);
        var token = pairing.TryPair(pairing.Begin().Code, "Pixel", "P9").Token!;

        using var ws = new ClientWebSocket();
        ws.Options.SetRequestHeader("Authorization", $"Bearer {token}");
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/api/v1/live"), CancellationToken.None);
        Assert.Contains("\"Old name\"", await ReceiveText(ws));

        name = "New name";
        feed.Touch();
        Assert.Contains("\"New name\"", await ReceiveText(ws)); // ReceiveText 는 10초 안에 와야 한다(하트비트는 60초)
    }

    /// <summary>
    /// 사설망의 자체 호스팅 UnifiedPush 엔드포인트는 거부하되, 휴대폰이 원인을 사용자에게 알릴 수 있게 따로 표시한다(#344).
    /// 다른 구독 오류는 예전과 같은 <c>invalid_subscription</c>.
    /// </summary>
    [Fact]
    public async Task PushRegistration_PrivateHost_GetsItsOwnErrorCode()
    {
        var store = new MobileDeviceStore(_dir);
        var pairing = new PairingService(store);
        using var server = new MobileApiServer(new MobileUsageFeed(), store, pairing, () => "TEST-PC");
        var port = FreePort();
        server.Start(new MobileServerOptions(port, Lan: false, Tailscale: false, BindLoopback: true));
        await WaitUntil(() => server.Status().Listening);
        var token = pairing.TryPair(pairing.Begin().Code, "Pixel", "P9").Token!;
        using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };

        async Task<(HttpStatusCode, string)> Register(PushSubscriptionRequest body)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/push")
            {
                Content = new StringContent(JsonSerializer.Serialize(body, MobileProtocol.Json), Encoding.UTF8, "application/json"),
            };
            req.Headers.Authorization = new("Bearer", token);
            using var res = await http.SendAsync(req);
            var error = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;
            return (res.StatusCode, error.TryGetProperty("error", out var e) ? e.GetString()! : "");
        }

        var sample = MobilePushTests.SampleSubscription();
        Assert.Equal((HttpStatusCode.BadRequest, PushPayload.HostNotAllowedError),
            await Register(sample with { Endpoint = "https://192.168.0.20/upAbc?up=1" }));
        Assert.Equal((HttpStatusCode.BadRequest, "invalid_subscription"),
            await Register(sample with { Endpoint = "http://ntfy.sh/upAbc" }));
        Assert.Equal((HttpStatusCode.OK, ""), await Register(sample));
    }

    private static StringContent Json(object value) =>
        new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");

    private static async Task<string> ReceiveText(ClientWebSocket ws)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var buffer = new byte[64 * 1024];
        using var ms = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await ws.ReceiveAsync(buffer, cts.Token);
            ms.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
