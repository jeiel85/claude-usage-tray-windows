using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ClaudeUsageTray.Services.Mobile;

public enum PairOutcome { Paired, InvalidCode, Expired, Locked }

public sealed record PairResult(PairOutcome Outcome, string? DeviceId = null, string? Token = null);

/// <summary>
/// QR 일회용 페어링 코드(Homebase DECISIONS M-2 와 같은 규칙).
/// 활성 코드는 하나뿐(새 QR 이 이전 것을 무효화), 5분 수명, 1회용, 5분에 10번 틀리면 잠근다.
/// 실패는 QR 이 떠 있는 동안만 세고, 새 QR 을 만들면 다시 센다(#290) — Cloudflare 경로를 켜면 인터넷의 누구나 이 요청을 보낼 수
/// 있어서, QR 을 띄우기 전부터 틀린 코드를 보내 두면 사용자가 5분간 페어링을 못 했다. 코드가 128bit 라 코드마다 10번이면 추측에 충분히 좁다.
/// </summary>
public sealed class PairingService
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(5);
    public const int MaxFailures = 10;

    private readonly MobileDeviceStore _store;
    private readonly TimeProvider _time;
    private readonly object _gate = new();
    private readonly Queue<DateTimeOffset> _failures = new();
    private string? _code;
    private DateTimeOffset _expiresAt;

    public PairingService(MobileDeviceStore store, TimeProvider? time = null)
    {
        _store = store;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// Input : 없음
    /// Output: 새 코드(128bit base64url)와 만료 시각
    /// 핵심 로직: 128bit 라 추측은 사실상 불가능하지만, 같은 LAN 의 누구나 시도할 수 있으므로 잠금(<see cref="TryPair"/>)을 함께 둔다.
    /// </summary>
    public (string Code, DateTimeOffset ExpiresAt) Begin()
    {
        lock (_gate)
        {
            _code = Base64Url(RandomNumberGenerator.GetBytes(16));
            _failures.Clear();
            // 초 단위로 자른다(#253) — 7자리 소수초는 QR 에 10자를 더할 뿐이고 읽는 쪽(카운트다운)은 초만 쓴다.
            var expiresAt = _time.GetUtcNow() + CodeLifetime;
            _expiresAt = expiresAt.AddTicks(-(expiresAt.Ticks % TimeSpan.TicksPerSecond));
            return (_code, _expiresAt);
        }
    }

    /// <summary>창을 닫거나 기능을 끌 때 남은 코드를 버린다 — 화면에서 사라진 QR 이 5분간 살아 있을 이유가 없다.</summary>
    public void Cancel()
    {
        lock (_gate) _code = null;
    }

    /// <summary>
    /// Input : 휴대폰이 보낸 코드·기기 이름·모델
    /// Output: 성공이면 기기 ID 와 256bit 토큰(평문은 이때 한 번만 나간다)
    /// 핵심 로직: 실패를 먼저 세고(잠금 확인) 그 뒤 고정시간 비교 — 비교 시간으로 코드를 한 글자씩 맞혀 가지 못하게.
    ///           만료는 맞는 코드일 때만 알려 준다(틀린 코드에 "만료" 를 답하면 코드가 있었다는 사실이 새어 나간다).
    /// </summary>
    public PairResult TryPair(string? code, string? deviceName, string? deviceModel, string? kind = null)
    {
        lock (_gate)
        {
            var now = _time.GetUtcNow();
            while (_failures.Count > 0 && now - _failures.Peek() > FailureWindow) _failures.Dequeue();
            if (_failures.Count >= MaxFailures) return new PairResult(PairOutcome.Locked);

            if (_code is null || string.IsNullOrEmpty(code) ||
                !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(_code), Encoding.ASCII.GetBytes(code)))
            {
                // 떠 있는 QR 이 없으면(코드 없음·만료) 맞힐 코드도 없으므로 잠금에 세지 않는다.
                if (_code is not null && now <= _expiresAt) _failures.Enqueue(now);
                return new PairResult(PairOutcome.InvalidCode);
            }

            if (now > _expiresAt)
            {
                _code = null;
                return new PairResult(PairOutcome.Expired);
            }

            _code = null;
            var token = Base64Url(RandomNumberGenerator.GetBytes(32));
            var device = _store.Add(CleanName(deviceName), CleanModel(deviceModel), HashToken(token), MobileDeviceKind.Normalize(kind));
            return new PairResult(PairOutcome.Paired, device.DeviceId, token);
        }
    }

    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    public static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string CleanName(string? name)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) return "Android";
        return n.Length > 64 ? n[..64] : n;
    }

    private static string? CleanModel(string? model)
    {
        var m = model?.Trim();
        if (string.IsNullOrEmpty(m)) return null;
        return m.Length > 64 ? m[..64] : m;
    }
}

/// <summary>
/// 페어링 QR 을 https 링크로 만든다(Homebase DECISIONS M-20):
/// <c>https://jeiel85.github.io/claude-usage-tray-windows/pair/#&lt;base64url(오퍼 JSON)&gt;</c>.
/// 앱이 있으면 링크가 앱의 페어링 화면을 열고, 없으면 휴대폰 기본 카메라가 설치 안내 페이지(<c>docs/pair/</c>)를 연다.
/// 오퍼는 fragment(#)에 있어 브라우저가 서버로 보내지 않으므로 일회용 코드가 접근 로그에 남지 않는다.
/// </summary>
public static class PairingLink
{
    public const string Prefix = "https://jeiel85.github.io/claude-usage-tray-windows/pair/#";

    public static string Build(PairingOffer offer) =>
        Prefix + PairingService.Base64Url(JsonSerializer.SerializeToUtf8Bytes(offer, MobileProtocol.Json));

    /// <summary>
    /// 압축 오퍼(<see cref="CompactOffer"/>, #253) 링크 — QR 이 6~8 버전 작아진다. 옛 휴대폰 앱은 읽지 못하므로 아직 화면에는 쓰지 않는다
    /// (<c>docs/DECISIONS.md</c> D-3 의 전환 조건). 압축할 수 없는 오퍼면 <see cref="Build"/> 와 같은 v1 링크.
    /// </summary>
    public static string BuildCompact(PairingOffer offer) =>
        CompactOffer.Write(offer) is { } bytes ? Prefix + PairingService.Base64Url(bytes) : Build(offer);

    /// <summary>링크 안의 오퍼 JSON. 이 앱 링크가 아니거나 base64 가 깨졌으면 null.</summary>
    public static string? DecodeJson(string link)
    {
        if (!link.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var b64 = link[Prefix.Length..].Replace('-', '+').Replace('_', '/');
        b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
        try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
        catch (FormatException) { return null; }
    }
}

/// <summary>
/// 압축 페어링 오퍼(<c>"cu": 2</c>, #253, <c>docs/DECISIONS.md</c> D-3·<c>docs/MOBILE_PROTOCOL.md</c>):
/// <c>{"cu":2,"i":pcId,"n":pcName,"c":code,"x":만료(유닉스 초),"h":LAN 인증서 SHA-256(base64url),"e":[["l","192.168.0.10"],["c","…",8443]]}</c>.
/// 경로 한 줄은 [전송 약자, 호스트, 포트(기본값이면 생략)] — TLS 여부는 전송이 정한다(LAN·Cloudflare 만 TLS).
/// LAN 인증서는 한 서버의 것이라 모든 LAN 경로가 <c>h</c> 하나를 함께 쓴다. 모르는 약자의 줄은 건너뛴다.
/// </summary>
public static class CompactOffer
{
    public const int Marker = 2;

    private static readonly (string Transport, string Code, int DefaultPort, bool Tls)[] Transports =
    [
        (MobileTransport.Lan, "l", MobileProtocol.DefaultPort, true),
        (MobileTransport.Tailscale, "t", MobileProtocol.DefaultPort, false),
        (MobileTransport.Cloudflare, "c", 443, true),
        (MobileTransport.Loopback, "o", MobileProtocol.DefaultPort, false),
    ];

    /// <summary>
    /// Input : v1 오퍼
    /// Output: 압축 JSON(UTF-8). 압축 형식으로 같은 뜻을 담을 수 없으면(LAN 인증서가 여럿, 전송과 다른 TLS, 모르는 전송) null
    /// </summary>
    public static byte[]? Write(PairingOffer offer)
    {
        var lanPins = offer.Endpoints.Where(e => e.Transport == MobileTransport.Lan)
            .Select(e => e.CertSha256?.ToLowerInvariant()).Distinct().ToList();
        if (lanPins.Count > 1 || lanPins is [null]) return null;
        foreach (var e in offer.Endpoints)
        {
            var t = Transports.FirstOrDefault(x => x.Transport == e.Transport);
            if (t.Transport is null || t.Tls != e.Tls || (e.Transport != MobileTransport.Lan && e.CertSha256 is not null))
                return null;
        }

        var buffer = new ArrayBufferWriter<byte>();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteNumber("cu", Marker);
            w.WriteString("i", offer.PcId);
            w.WriteString("n", offer.PcName);
            w.WriteString("c", offer.Code);
            w.WriteNumber("x", offer.ExpiresAt.ToUnixTimeSeconds());
            if (lanPins is [{ } pin])
            {
                try { w.WriteString("h", PairingService.Base64Url(Convert.FromHexString(pin))); }
                catch (FormatException) { return null; }
            }
            w.WriteStartArray("e");
            foreach (var e in offer.Endpoints)
            {
                var t = Transports.First(x => x.Transport == e.Transport);
                w.WriteStartArray();
                w.WriteStringValue(t.Code);
                w.WriteStringValue(e.Host);
                if (e.Port != t.DefaultPort) w.WriteNumberValue(e.Port);
                w.WriteEndArray();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>
    /// Input : 오퍼 JSON
    /// Output: 압축 오퍼(<c>cu</c> 2)면 v1 과 같은 모양의 오퍼(<c>Cu</c> = <see cref="Marker"/>), 아니면 null.
    ///         경로의 보안 불변식은 여기서 보지 않는다 — 부르는 쪽이 v1 과 같은 검사(<c>PeerSyncClient.IsValidEndpoint</c>)를 한다.
    /// </summary>
    public static PairingOffer? Read(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("cu", out var cu)
                || cu.ValueKind != JsonValueKind.Number || !cu.TryGetInt32(out var marker) || marker != Marker)
                return null;

            var pin = Text(r, "h") is { } h ? PinHex(h) : null;
            var endpoints = new List<MobileEndpoint>();
            if (r.TryGetProperty("e", out var rows) && rows.ValueKind == JsonValueKind.Array)
            {
                foreach (var row in rows.EnumerateArray())
                {
                    if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 2
                        || row[0].ValueKind != JsonValueKind.String || row[1].ValueKind != JsonValueKind.String)
                        continue;
                    var code = row[0].GetString();
                    var t = Transports.FirstOrDefault(x => x.Code == code);
                    if (t.Transport is null) continue;
                    var port = t.DefaultPort;
                    if (row.GetArrayLength() > 2 && !(row[2].ValueKind == JsonValueKind.Number && row[2].TryGetInt32(out port)))
                        continue;
                    endpoints.Add(new MobileEndpoint(t.Transport, row[1].GetString()!, port, t.Tls,
                        t.Transport == MobileTransport.Lan ? pin : null));
                }
            }

            var expires = r.TryGetProperty("x", out var x) && x.ValueKind == JsonValueKind.Number && x.TryGetInt64(out var seconds)
                && seconds is > 0 and < 253402300800 // DateTimeOffset 범위(9999년) 안
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : DateTimeOffset.MinValue;
            return new PairingOffer(Marker, Text(r, "i") ?? "", Text(r, "n") ?? "", Text(r, "c") ?? "", expires, endpoints);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement o, string name) =>
        o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>base64url 32바이트 → 소문자 hex 64자(v1 의 <c>certSha256</c> 모양). 깨졌으면 null.</summary>
    private static string? PinHex(string b64url)
    {
        var b64 = b64url.Replace('-', '+').Replace('_', '/');
        b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
        try
        {
            var bytes = Convert.FromBase64String(b64);
            return bytes.Length == 32 ? Convert.ToHexString(bytes).ToLowerInvariant() : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
