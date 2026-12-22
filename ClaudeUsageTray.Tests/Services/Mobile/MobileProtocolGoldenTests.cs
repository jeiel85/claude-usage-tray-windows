using System.IO;
using System.Text;
using System.Text.Json;
using ClaudeUsageTray.Services.Mobile;
using Xunit;

namespace ClaudeUsageTray.Tests.Services.Mobile;

/// <summary>
/// 휴대폰 프로토콜 형식 고정(#220). 앱(Kotlin)이 같은 픽스처를 파싱하므로, 여기서 직렬화 결과가 바뀌면
/// 앱 쪽 파서도 함께 고쳐야 한다는 신호다. 의도한 변경이면 <c>CUT_UPDATE_GOLDEN=1</c> 로 다시 쓴다.
/// </summary>
public class MobileProtocolGoldenTests
{
    private static string FixtureDir()
    {
        // 저장소 밖에서 빌드한 테스트(예: 리눅스 검증용 하네스)는 경로를 환경 변수로 받는다.
        if (Environment.GetEnvironmentVariable("CUT_REPO_ROOT") is { Length: > 0 } root)
            return Path.Combine(root, "docs", "mobile-protocol");
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "claude-usage-tray-windows.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "docs", "mobile-protocol");
    }

    internal static void AssertGoldenFile(string name, string actual) => AssertGolden(name, actual);

    private static void AssertGolden(string name, string actual)
    {
        var path = Path.Combine(FixtureDir(), name);
        if (Environment.GetEnvironmentVariable("CUT_UPDATE_GOLDEN") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, actual);
        }
        Assert.Equal(File.ReadAllText(path).ReplaceLineEndings("\n").TrimEnd(), actual.ReplaceLineEndings("\n").TrimEnd());
    }

    private static readonly JsonSerializerOptions Pretty = new(MobileProtocol.Json) { WriteIndented = true };

    [Fact]
    public void SnapshotMatchesFixture() =>
        AssertGolden("usage-snapshot.v1.json", JsonSerializer.Serialize(MobileProtocolFixtures.Snapshot(), Pretty));

    [Fact]
    public void OfferMatchesFixture() =>
        AssertGolden("pairing-offer.v1.json", JsonSerializer.Serialize(MobileProtocolFixtures.Offer(), Pretty));

    [Fact]
    public void PairingLinkMatchesFixture() =>
        AssertGolden("pairing-link.v1.txt", PairingLink.Build(MobileProtocolFixtures.Offer()));

    // 압축 오퍼(#253, D-3). 휴대폰 ProtocolTest 가 같은 링크를 v1 과 같은 오퍼로 읽는지 본다.
    [Fact]
    public void CompactOfferMatchesFixture() =>
        AssertGolden("pairing-offer.v2.json", Encoding.UTF8.GetString(CompactOffer.Write(MobileProtocolFixtures.Offer())!));

    [Fact]
    public void CompactPairingLinkMatchesFixture() =>
        AssertGolden("pairing-link.v2.txt", PairingLink.BuildCompact(MobileProtocolFixtures.Offer()));

    [Fact]
    public void CompactOfferReadsBackAsTheSameOffer()
    {
        var v1 = MobileProtocolFixtures.Offer();
        var read = CompactOffer.Read(PairingLink.DecodeJson(PairingLink.BuildCompact(v1))!);
        Assert.NotNull(read);
        Assert.Equal(CompactOffer.Marker, read!.Cu);
        Assert.Equal((v1.PcId, v1.PcName, v1.Code, v1.ExpiresAt), (read.PcId, read.PcName, read.Code, read.ExpiresAt));
        Assert.Equal(v1.Endpoints, read.Endpoints);
        // v1 JSON 은 압축 오퍼가 아니다 — 부르는 쪽이 v1 으로 읽는다.
        Assert.Null(CompactOffer.Read(JsonSerializer.Serialize(v1, MobileProtocol.Json)));
    }

    [Fact]
    public void CompactOfferKeepsNonDefaultPortsAndSkipsUnknownRows()
    {
        // "c" 는 없앤 Cloudflare 경로(#379)의 약자다 — 옛 PC 의 코드에 남아 있어도 모르는 줄로 건너뛴다.
        var read = CompactOffer.Read("""{"cu":2,"i":"p","n":"N","c":"k","x":1794625500,"e":[["t","100.64.0.1",50000],["z","x"],["c","a.example.com"],["l","10.0.0.2","bad"]]}""");
        Assert.NotNull(read);
        Assert.Equal([new MobileEndpoint(MobileTransport.Tailscale, "100.64.0.1", 50000, false)], read!.Endpoints);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1794625500), read.ExpiresAt);
    }

    // #381: 없앤 전송의 값·약자를 새 경로가 가져가면, 옛 PC 가 거기 적어 보내는 주소로 접속하게 된다.
    [Fact]
    public void ReservedTransportsAreNeverReused()
    {
        Assert.Equal("c", MobileTransport.Reserved["cloudflare"]);
        var current = typeof(MobileTransport).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToList();
        Assert.Contains(MobileTransport.Tailscale, current);
        foreach (var (transport, code) in MobileTransport.Reserved)
        {
            Assert.DoesNotContain(transport, current);
            Assert.DoesNotContain(CompactOffer.Transports, t => t.Transport == transport || t.Code == code);
            string[] hosts = ["192.168.0.2", "100.64.0.1", "pc.tail1234.ts.net", "127.0.0.1", "a.trycloudflare.com"];
            Assert.All(hosts, host => Assert.False(
                PeerSyncClient.IsValidEndpoint(new MobileEndpoint(transport, host, 443, true, new string('a', 64)))));
        }
    }

    [Fact]
    public void OfferThatCompactCannotCarryStaysV1()
    {
        // LAN 인증서가 둘이면 h 하나로 담을 수 없다 — 같은 뜻을 잃느니 v1 링크로 둔다.
        var offer = MobileProtocolFixtures.Offer() with
        {
            Endpoints =
            [
                new(MobileTransport.Lan, "192.168.0.10", MobileProtocol.DefaultPort, true, new string('a', 64)),
                new(MobileTransport.Lan, "192.168.0.11", MobileProtocol.DefaultPort, true, new string('b', 64)),
            ],
        };
        Assert.Null(CompactOffer.Write(offer));
        Assert.Equal(PairingLink.Build(offer), PairingLink.BuildCompact(offer));
    }

    [Fact]
    public void EndpointsMatchFixture() =>
        AssertGolden("endpoints.v1.json", JsonSerializer.Serialize(
            new EndpointsResponse(MobileProtocol.Schema, MobileProtocolFixtures.Endpoints()), Pretty));

    [Fact]
    public void PairingLinkRoundTrips()
    {
        var link = PairingLink.Build(MobileProtocolFixtures.Offer());
        Assert.StartsWith(PairingLink.Prefix, link);
        var json = PairingLink.DecodeJson(link);
        Assert.NotNull(json);
        using var doc = JsonDocument.Parse(json!);
        Assert.Equal(1, doc.RootElement.GetProperty("cu").GetInt32());
        Assert.Equal(MobileProtocolFixtures.Endpoints().Count, doc.RootElement.GetProperty("endpoints").GetArrayLength());
    }

    [Fact]
    public void AccountHashMergesSameAccountAcrossPcsButNotUnknownAccounts()
    {
        var a = MobileAccountHash.For("claude", "org|acct", "pc-a");
        var b = MobileAccountHash.For("claude", "org|acct", "pc-b");
        Assert.Equal(a.Hash, b.Hash);
        Assert.Equal(MobileAccountScope.Account, a.Scope);

        // 계정을 모르는 PC 끼리는 합쳐지지 않는다(다른 계정일 수 있으므로).
        var u1 = MobileAccountHash.For("antigravity", null, "pc-a");
        var u2 = MobileAccountHash.For("antigravity", "  ", "pc-b");
        Assert.NotEqual(u1.Hash, u2.Hash);
        Assert.Equal(MobileAccountScope.Device, u1.Scope);

        // 같은 키라도 provider 가 다르면 다른 계정이다.
        Assert.NotEqual(a.Hash, MobileAccountHash.For("codex", "org|acct", "pc-a").Hash);
        Assert.Matches("^[0-9a-f]{64}$", a.Hash);
    }
}
