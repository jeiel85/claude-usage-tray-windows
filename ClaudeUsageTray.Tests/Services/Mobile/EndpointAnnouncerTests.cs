using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClaudeUsageTray.Services.Mobile;
using Xunit;

namespace ClaudeUsageTray.Tests.Services.Mobile;

/// <summary>
/// 경로 갱신 푸시(#225, Homebase M-23): 서명·픽스처와 알림 규칙. LAN IP 가 바뀌거나 Tailscale 을 나중에 켜면 옛 경로로만 닿던
/// 휴대폰에 새 경로를 알린다. (원래 CloudflareTunnelTests 에 있던 것을 #379 에서 터널을 없애며 옮겼다.)
/// </summary>
public class EndpointAnnouncerTests
{
    [Fact]
    public void EndpointsPushMatchesFixtureAndVerifiesWithTheDeviceToken()
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(MobileProtocolFixtures.DeviceToken))).ToLowerInvariant();
        var bytes = PushEndpoints.Serialize(MobileProtocolFixtures.PcId, MobileProtocolFixtures.Endpoints(), MobileProtocolFixtures.Now, hash);
        var pretty = new JsonSerializerOptions(MobileProtocol.Json) { WriteIndented = true };
        var envelope = JsonSerializer.Deserialize<PushEndpointsEnvelope>(bytes, MobileProtocol.Json)!;
        MobileProtocolGoldenTests.AssertGoldenFile("push-endpoints.v1.json", JsonSerializer.Serialize(envelope, pretty));

        Assert.Equal(PushEndpoints.Kind, envelope.Kind);
        var data = Base64Url.Decode(envelope.Data);
        // 휴대폰이 하는 검사: 토큰 → SHA-256 원시 32바이트를 키로 HMAC.
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(MobileProtocolFixtures.DeviceToken));
        Assert.Equal(HMACSHA256.HashData(key, data), Base64Url.Decode(envelope.Mac));
        var inner = JsonSerializer.Deserialize<PushEndpointsData>(data, MobileProtocol.Json)!;
        Assert.Equal(MobileProtocolFixtures.PcId, inner.PcId);
        Assert.Equal(MobileProtocolFixtures.Endpoints(), inner.Endpoints);
        Assert.True(bytes.Length <= WebPushEncryption.MaxPlaintextBytes);
    }

    private sealed class FakeTime(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task AnnouncerSendsNewPathsOncePerPhoneAndRetriesOnlyMissedOnes()
    {
        var time = new FakeTime(MobileProtocolFixtures.Now);
        var lan = new MobileEndpoint(MobileTransport.Lan, "192.168.0.10", 47830, true, MobileProtocolFixtures.Pin);
        var ts1 = new MobileEndpoint(MobileTransport.Tailscale, "100.101.102.103", 47830, false);
        var lan2 = new MobileEndpoint(MobileTransport.Lan, "192.168.0.23", 47830, true, MobileProtocolFixtures.Pin);
        IReadOnlyList<MobileEndpoint> endpoints = [lan];
        IReadOnlyList<string> targets = ["phone-a", "phone-b"];
        var accepting = new HashSet<string> { "phone-a", "phone-b" };
        var sent = new List<(string Device, int Count)>();
        using var announcer = new EndpointAnnouncer(() => endpoints, () => targets, (list, ids, _) =>
        {
            foreach (var id in ids) sent.Add((id, list.Count));
            return Task.FromResult<IReadOnlyList<string>>(ids.Where(accepting.Contains).ToList());
        }, time);

        Assert.False(await announcer.TickAsync()); // 첫 관찰: 아직 안정되지 않음
        Assert.True(await announcer.TickAsync());  // 두 번 같으면 두 휴대폰에 보낸다
        Assert.Equal(2, sent.Count);
        Assert.False(await announcer.TickAsync()); // 이미 알린 목록

        // Tailscale 을 켜 새 경로가 생겼지만 phone-b 가 받지 못했다.
        endpoints = [lan, ts1];
        accepting.Remove("phone-b");
        Assert.False(await announcer.TickAsync());
        Assert.True(await announcer.TickAsync());
        Assert.Equal(4, sent.Count);

        // 재시도 간격 전에는 보내지 않고, 지나면 받지 못한 phone-b 에만 다시 보낸다.
        accepting.Add("phone-b");
        Assert.False(await announcer.TickAsync());
        time.Now += EndpointAnnouncer.RetryAfter;
        Assert.True(await announcer.TickAsync());
        Assert.Equal(("phone-b", 2), sent[^1]);
        Assert.Equal(5, sent.Count);

        // 경로가 빠지기만 하면 보내지 않는다(Wi-Fi 끊김).
        endpoints = [ts1];
        await announcer.TickAsync();
        Assert.False(await announcer.TickAsync());

        // DHCP 로 LAN 주소가 바뀌면 다시 알린다.
        endpoints = [lan2, ts1];
        await announcer.TickAsync();
        Assert.True(await announcer.TickAsync());
        Assert.Equal(7, sent.Count);

        // 나중에 푸시를 등록한 휴대폰도 한 번 받는다.
        targets = ["phone-a", "phone-b", "phone-c"];
        accepting.Add("phone-c");
        Assert.True(await announcer.TickAsync());
        Assert.Equal(("phone-c", 2), sent[^1]);
    }

    [Fact]
    public void SecretRoundTrips()
    {
        var stored = MobileSecret.Protect("secret-api-key");
        Assert.DoesNotContain("secret-api-key", OperatingSystem.IsWindows() ? stored : "");
        Assert.Equal("secret-api-key", MobileSecret.Unprotect(stored));
        Assert.Null(MobileSecret.Unprotect(""));
        Assert.Null(MobileSecret.Unprotect("not base64 at all"));
    }
}
