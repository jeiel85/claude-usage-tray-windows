package io.github.jeiel85.claudeusage.net

import io.github.jeiel85.claudeusage.domain.AccountAggregator
import io.github.jeiel85.claudeusage.domain.PcView
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import java.io.File
import java.time.OffsetDateTime

/**
 * Parses the same fixtures the PC's MobileProtocolGoldenTests serialize (docs/mobile-protocol), so
 * the PC and the app can't drift apart silently.
 */
class ProtocolTest {

    private fun fixture(name: String): String {
        // Gradle runs unit tests with the module directory (mobile/app) as the working directory.
        val candidates = listOf(File("../../docs/mobile-protocol/$name"), File("docs/mobile-protocol/$name"))
        return candidates.first { it.exists() }.readText(Charsets.UTF_8)
    }

    private fun ms(iso: String) = OffsetDateTime.parse(iso).toInstant().toEpochMilli()

    @Test
    fun snapshot_fixture_parses_every_provider() {
        val s = UsageSnapshot.parse(fixture("usage-snapshot.v1.json"))
        assertEquals("HOME-PC", s.pcName)
        assertEquals("0123456789abcdef0123456789abcdef", s.pcId)
        assertEquals(ms("2026-11-14T03:00:00+00:00"), s.tsMs)
        assertEquals(listOf("claude", "codex", "antigravity"), s.providers.map { it.provider })

        val claude = s.providers[0]
        assertTrue(claude.isAccountScoped)
        assertEquals("김민준 · Acme Corp", claude.accountLabel)
        val q = claude.quota!!
        assertTrue(q.hasData)
        assertEquals("max", q.planType)
        val short = q.gauges.first { it.kind == GaugeKind.SHORT }
        assertEquals(0.42, short.usage, 1e-9)
        assertEquals(300, short.windowMinutes) // Claude's 5-hour window, implied
        assertEquals(ms("2026-11-14T05:00:00+00:00"), short.resetAtMs)
        val long = q.gauges.first { it.kind == GaugeKind.LONG }
        assertEquals(0.18, long.usage, 1e-9)
        assertEquals(7 * 24 * 60, long.windowMinutes)
        val opus = q.gauges.first { it.kind == GaugeKind.NAMED }
        assertEquals("Opus", opus.name)
        assertEquals(0.7, opus.usage, 1e-9)
        val extra = q.gauges.first { it.kind == GaugeKind.EXTRA }
        assertEquals(0.05, extra.usage, 1e-9)
        assertEquals("$2.50 / $50.00", q.extraCreditsLabel)
        assertEquals(2_734_000L, claude.today!!.totalTokens)
        assertEquals("2026-11-14", claude.today!!.date)
        // Console credits (#365): minor units, grant → expiry for the time-line.
        val console = q.consoleCredits!!
        assertEquals(5780L, console.remainingMinor)
        assertEquals(10000L, console.grantedMinor)
        assertEquals(2, console.exponent)
        assertEquals("USD", console.currency)
        assertEquals(ms("2026-12-04T03:00:00+00:00"), console.expiresAtMs)
        assertEquals(ms("2026-11-04T03:00:00+00:00"), console.grantedAtMs)
        assertEquals(0.422, console.usedFraction, 1e-9)
        assertEquals(1.0 / 3.0, console.timeProgress(ms("2026-11-14T03:00:00+00:00"))!!, 1e-9)
        assertNull(console.timeProgress(ms("2026-12-05T00:00:00+00:00")))
        assertNull(q.codexCredits)

        val codex = s.providers[1]
        assertEquals(listOf(GaugeKind.SHORT, GaugeKind.LONG), codex.quota!!.gauges.map { it.kind })
        assertEquals(10080, codex.quota!!.gauges[1].windowMinutes)
        assertNull(codex.today)
        assertEquals(CodexCredits(12.5, unlimited = false), codex.quota!!.codexCredits)
        assertEquals(ms("2026-11-14T03:00:00+00:00"), codex.quota!!.creditsObservedAtMs)
        assertNull(q.creditsObservedAtMs) // field omitted when the PC has no credit read time
        assertNull(codex.quota!!.consoleCredits)

        val antigravity = s.providers[2]
        assertEquals(ProviderUsage.SCOPE_DEVICE, antigravity.accountScope)
        assertEquals("api_failed", antigravity.errorKind)
        assertNull(antigravity.quota)
    }

    /**
     * DeepSeek free API (100milionseek, #318): the PC sends its daily allowance as one short window with
     * shortWindowMinutes 1440 — the same JSON HmsMobileFeedTests checks on the PC side.
     */
    @Test
    fun deepseek_daily_allowance_parses_as_one_day_window() {
        val s = UsageSnapshot.parse(
            """
            {"schema":1,"ts":"2026-11-14T03:00:00+00:00","pcId":"p","pcName":"HOME-PC","appVersion":"1.72.0",
             "providers":[{"provider":"100milionseek","accountHash":"${"c".repeat(64)}","accountScope":"account",
              "accountLabel":"","observedAt":"2026-11-14T03:00:00+00:00","errorKind":"",
              "quota":{"hasData":true,"observedAtUtc":"2026-11-14T03:00:00+00:00","shortUsagePercent":0.25,
               "shortResetAt":"2026-11-15T00:00:00+00:00","isShortResetEstimated":false,"longUsagePercent":0,
               "extraUsageEnabled":false,"extraHasLimit":false,"extraCreditsLabel":"","planType":"",
               "shortWindowMinutes":1440,"hasLongWindow":false,"tierName":"","paidTierName":"",
               "models":[],"additionalQuotas":[]}}]}
            """.trimIndent(),
        )
        val deepseek = s.providers.single()
        assertEquals("100milionseek", deepseek.provider)
        val gauge = deepseek.quota!!.gauges.single()
        assertEquals(GaugeKind.SHORT, gauge.kind)
        assertEquals(0.25, gauge.usage, 1e-9)
        assertEquals(24 * 60, gauge.windowMinutes)
        assertEquals(ms("2026-11-15T00:00:00+00:00"), gauge.resetAtMs)
    }

    /**
     * The PC→phone path for real (#320): usage-snapshot.served.v1.json is the first /api/v1/live frame of a paired
     * PC server whose feed got its values from the PC's own producers (MobileServedSnapshotTests). Parsing it and
     * grouping it into account cards is what the Accounts tab does with a live frame — so a new provider that the PC
     * starts sending is checked to become a card without pairing a phone.
     */
    @Test
    fun served_live_frame_becomes_account_cards() {
        val s = UsageSnapshot.parse(fixture("usage-snapshot.served.v1.json"))
        assertEquals("HOME-PC", s.pcName)
        val now = ms("2026-11-14T03:00:00+00:00")
        val cards = AccountAggregator.aggregate(
            listOf(PcView(s.pcId, s.pcName, true, s, now)), now, todayDate = "2026-11-14",
        )
        assertEquals(listOf("claude", "opencode", "100milionseek", "antigravity"), cards.map { it.provider })
        assertTrue(cards.all(AccountAggregator::hasUsage))

        // OpenCode·Antigravity windows carry the PC's own lengths (#272): November's monthly window is 31 days here
        // because the PC counts from one month before the 30 Nov reset; Antigravity's weekly bucket has no window name.
        assertEquals(listOf(300, 7 * 24 * 60, 31 * 24 * 60), cards[1].gauges.map { it.windowMinutes })
        assertEquals(listOf(300, 7 * 24 * 60), cards[3].gauges.map { it.windowMinutes })

        val claude = cards[0]
        assertEquals("김민준 · Acme Corp", claude.label)
        assertEquals("max", claude.planType)
        assertEquals(listOf(GaugeKind.SHORT, GaugeKind.LONG), claude.gauges.map { it.kind })
        assertEquals(2_734_000L, claude.today?.totalTokens)

        val deepseek = cards[2]
        assertTrue(deepseek.accountScoped)
        assertTrue(AccountAggregator.authFailedOn(deepseek).isEmpty())
        val gauge = deepseek.gauges.single()
        assertEquals(0.25, gauge.usage, 1e-9)
        assertEquals(24 * 60, gauge.windowMinutes)
        assertEquals(ms("2026-11-15T00:00:00+00:00"), gauge.resetAtMs)
    }

    @Test
    fun pairing_link_fixture_decodes_to_an_offer() {
        val link = fixture("pairing-link.v1.txt").trim()
        assertTrue(PairingLink.isLink(link))
        val offer = PairingOffer.parse(link)
        assertNotNull(offer)
        assertEquals("HOME-PC", offer!!.pcName)
        assertEquals(3, offer.endpoints.size)
        val ts = offer.endpoints.first { it.transport == Endpoint.TAILSCALE }
        assertFalse(ts.tls) // WireGuard encrypts the tailnet
        assertNull(ts.certSha256)
        assertEquals("http://home-pc.tail1234.ts.net:47830/api/v1/live", ts.url("/api/v1/live"))
        val lan = offer.endpoints.first { it.transport == Endpoint.LAN }
        assertTrue(lan.tls)
        assertEquals(64, lan.certSha256!!.length)
        assertEquals("https://192.168.0.10:47830/api/v1/live", lan.url("/api/v1/live"))
    }

    @Test
    fun compact_pairing_link_reads_as_the_same_offer() {
        // The PC's compact form (#253, D-3) — same PC, code and paths as the full v1 fixture, in a smaller QR.
        val v1 = PairingOffer.parse(fixture("pairing-link.v1.txt").trim())!!
        val link = fixture("pairing-link.v2.txt").trim()
        assertTrue(PairingLink.isLink(link))
        assertTrue(link.length < fixture("pairing-link.v1.txt").trim().length * 2 / 3)
        assertEquals(v1, PairingOffer.parse(link))
        assertEquals(v1, PairingOffer.parse(fixture("pairing-offer.v2.json")))
    }

    @Test
    fun compact_rows_keep_ports_skip_unknown_letters_and_still_check_each_path() {
        val o = PairingOffer.parse(
            """{"cu":2,"i":"p","n":"N","c":"k","x":1794625500,"h":"T5qKfRwrPk9aa3yNng8RIjNEVWZ3iJkAqrvM3e7_ABE",
               "e":[["t","100.64.0.1",50000],["z","x"],["c","a.example.com"],["l","8.8.8.8"],["l","10.0.0.2","bad"],["l","10.0.0.3"]]}""",
        )!!
        // "c" was the Cloudflare Tunnel path (#379): an old PC's offer still parses, without that row.
        assertEquals(listOf("tailscale|100.64.0.1|50000", "lan|10.0.0.3|47830"), o.endpoints.map { it.key })
        assertEquals(listOf(false, true), o.endpoints.map { it.tls })
        assertEquals("4f9a8a7d1c2b3e4f5a6b7c8d9e0f11223344556677889900aabbccddeeff0011", o.endpoints.last().certSha256)
        // Without the pin a LAN row is no path at all (TLS pinning is not optional), so this offer has none left.
        assertNull(PairingOffer.parse("""{"cu":2,"i":"p","n":"N","c":"k","e":[["l","10.0.0.3"]]}"""))
    }

    /**
     * Old PCs still send removed transports (#379), so a new path must not take over their value or letter (#381):
     * it would send this phone to whatever address the old PC wrote there.
     */
    @Test
    fun reserved_transports_are_never_reused() {
        assertEquals(mapOf("cloudflare" to "c"), Endpoint.RESERVED_TRANSPORTS)
        for ((transport, letter) in Endpoint.RESERVED_TRANSPORTS) {
            assertFalse(letter in PairingOffer.COMPACT_TRANSPORTS)
            assertFalse(PairingOffer.COMPACT_TRANSPORTS.values.any { it.first == transport })
            // Hosts each current transport accepts: none of them passes under the removed name.
            for (host in listOf("192.168.0.2", "100.64.0.1", "pc.tail1234.ts.net", "127.0.0.1", "a.trycloudflare.com")) {
                val o = org.json.JSONObject().put("transport", transport).put("host", host).put("port", 443).put("tls", true)
                    .put("certSha256", "a".repeat(64))
                assertNull(Endpoint.parse(o))
            }
        }
    }

    @Test
    fun raw_offer_json_parses_and_foreign_qr_is_rejected() {
        assertNotNull(PairingOffer.parse(fixture("pairing-offer.v1.json")))
        // A Homebase QR (hb instead of cu) is not this app's code.
        assertNull(PairingOffer.parse("""{"hb":1,"pcId":"x","pcName":"y","code":"z","endpoints":[]}"""))
        assertNull(PairingOffer.parse("hello"))
    }

    @Test
    fun endpoints_fixture_parses() {
        val list = parseEndpointsResponse(fixture("endpoints.v1.json"))
        assertEquals(listOf(Endpoint.LAN, Endpoint.TAILSCALE, Endpoint.TAILSCALE), list.map { it.transport })
    }

    @Test(expected = ProtocolException::class)
    fun other_schema_is_refused_rather_than_half_parsed() {
        UsageSnapshot.parse("""{"schema":2,"pcId":"x","providers":[]}""")
    }

    @Test
    fun lan_endpoint_without_pin_is_dropped() {
        val json = org.json.JSONObject("""{"transport":"lan","host":"192.168.0.2","port":47830,"tls":true}""")
        assertNull(Endpoint.parse(json))
    }

    @Test
    fun endpoint_parse_rejects_url_injection_downgrade_and_unknown_transports() {
        val pin = "4f9a8a7d1c2b3e4f5a6b7c8d9e0f11223344556677889900aabbccddeeff0011"
        // URL injection chars
        assertNull(Endpoint.parse(org.json.JSONObject("""{"transport":"tailscale","host":"evil.ts.net/x#","port":47830,"tls":false}""")))
        assertNull(Endpoint.parse(org.json.JSONObject("""{"transport":"tailscale","host":"user@home-pc.tail1234.ts.net","port":47830,"tls":false}""")))
        // Cloudflare Tunnel was removed (#379): a path an older PC still sends, or one stored before, is dropped.
        assertNull(Endpoint.parse(org.json.JSONObject("""{"transport":"cloudflare","host":"pc.trycloudflare.com","port":443,"tls":true}""")))
        // Public IP for LAN
        assertNull(Endpoint.parse(org.json.JSONObject("""{"transport":"lan","host":"8.8.8.8","port":47830,"tls":true,"certSha256":"$pin"}""")))
        // Non-tailnet cleartext host for tailscale
        assertNull(Endpoint.parse(org.json.JSONObject("""{"transport":"tailscale","host":"evil.example.com","port":47830,"tls":false}""")))
        // Unknown transport
        assertNull(Endpoint.parse(org.json.JSONObject("""{"transport":"custom","host":"evil.example.com","port":80,"tls":false}""")))
        // Valid endpoints still pass
        assertNotNull(Endpoint.parse(org.json.JSONObject("""{"transport":"lan","host":"192.168.0.2","port":47830,"tls":true,"certSha256":"$pin"}""")))
        assertNotNull(Endpoint.parse(org.json.JSONObject("""{"transport":"tailscale","host":"100.101.102.103","port":47830,"tls":false}""")))
        assertNotNull(Endpoint.parse(org.json.JSONObject("""{"transport":"tailscale","host":"home-pc.tail1234.ts.net","port":47830,"tls":false}""")))
        assertNotNull(Endpoint.parse(org.json.JSONObject("""{"transport":"loopback","host":"127.0.0.1","port":47830,"tls":false}""")))
    }

    @Test
    fun passed_reset_time_shows_an_empty_window() {
        val g = Gauge(GaugeKind.SHORT, "", 0.9, resetAtMs = 1_000L, windowMinutes = 300)
        assertEquals(0.0, g.effective(nowMs = 2_000L).usage, 0.0)
        assertEquals(0.9, g.effective(nowMs = 500L).usage, 0.0)
    }

    // --- 시간선(#269): PC 의 UsageCalculator.TimeProgress 와 같은 위치, 모르면 그리지 않는다 ---

    @Test
    fun time_progress_is_the_elapsed_share_of_the_window() {
        val hour = 3_600_000L
        // 5시간 창이 2시간 남았으면 3/5 경과.
        val g = Gauge(GaugeKind.SHORT, "", 0.4, resetAtMs = 10 * hour, windowMinutes = 300)
        assertEquals(0.6, g.timeProgress(nowMs = 8 * hour)!!, 1e-9)
        assertEquals(0.0, g.timeProgress(nowMs = 5 * hour)!!, 1e-9)
        assertEquals(1.0, g.timeProgress(nowMs = 10 * hour)!!, 1e-9)
    }

    @Test
    fun time_progress_is_not_guessed_outside_the_window_or_without_its_length() {
        val hour = 3_600_000L
        val g = Gauge(GaugeKind.SHORT, "", 0.4, resetAtMs = 10 * hour, windowMinutes = 300)
        assertNull(g.timeProgress(nowMs = 11 * hour)) // 이미 초기화됨
        assertNull(g.timeProgress(nowMs = 4 * hour)) // 초기화가 창 길이보다 멀다 — 창 길이가 어긋난 값
        assertNull(g.copy(windowMinutes = null).timeProgress(nowMs = 8 * hour))
        assertNull(g.copy(windowMinutes = 0).timeProgress(nowMs = 8 * hour))
        assertNull(g.copy(resetAtMs = null).timeProgress(nowMs = 8 * hour))
        // 초기화가 지난 창은 effective() 가 초기화 시각을 지워 마커도 사라진다.
        assertNull(g.effective(nowMs = 11 * hour).timeProgress(nowMs = 11 * hour))
    }

    @Test
    fun opencode_windows_get_their_lengths() {
        val o = org.json.JSONObject(
            """{"hasData":true,"openCode":{
                "rolling":{"usagePercent":0.1,"resetAt":"2026-11-16T05:00:00+09:00"},
                "weekly":{"usagePercent":0.2,"resetAt":"2026-11-20T00:00:00+09:00"},
                "monthly":{"usagePercent":0.3,"resetAt":"2026-12-01T00:00:00+09:00"}}}""",
        )
        val gauges = Quota.parse(o, "opencode")!!.gauges
        assertEquals(listOf("rolling", "weekly", "monthly"), gauges.map { it.name })
        // 월간은 초기화 한 달 전부터 — 11월은 30일.
        assertEquals(listOf(300, 7 * 24 * 60, 30 * 24 * 60), gauges.map { it.windowMinutes })
    }

    @Test
    fun window_length_from_the_pc_wins_over_the_phone_inference() {
        // A PC from #272 on sends the length it uses itself; the phone's inference is only for older PCs.
        val o = org.json.JSONObject(
            """{"hasData":true,"openCode":{
                "rolling":{"usagePercent":0.1,"resetAt":"2026-11-16T05:00:00+09:00","windowMinutes":240},
                "monthly":{"usagePercent":0.3,"resetAt":"2026-12-01T00:00:00+09:00","windowMinutes":43200}}}""",
        )
        assertEquals(listOf(240, 43200), Quota.parse(o, "opencode")!!.gauges.map { it.windowMinutes })

        val a = org.json.JSONObject(
            """{"hasData":true,"models":[
                {"displayName":"Gemini","modelId":"gemini-weekly","window":"weekly","windowMinutes":1440,"remainingFraction":0.5},
                {"displayName":"Gemini 3 Pro","modelId":"gemini-3-pro","windowMinutes":300,"remainingFraction":0.5}]}""",
        )
        assertEquals(listOf(1440, 300), Quota.parse(a, "antigravity")!!.gauges.map { it.windowMinutes })
    }

    @Test
    fun antigravity_windows_come_from_the_window_name_or_the_bucket_id() {
        val o = org.json.JSONObject(
            """{"hasData":true,"models":[
                {"displayName":"Gemini","window":"weekly","remainingFraction":0.5,"resetAt":"2026-11-20T00:00:00+00:00"},
                {"displayName":"Gemini","window":"5h","remainingFraction":0.5,"resetAt":"2026-11-16T05:00:00+00:00"},
                {"displayName":"Claude","modelId":"claude-weekly","remainingFraction":0.5,"resetAt":"2026-11-20T00:00:00+00:00"},
                {"displayName":"Gemini 3 Pro","modelId":"gemini-3-pro","remainingFraction":0.5,"resetAt":"2026-11-16T05:00:00+00:00"}]}""",
        )
        val gauges = Quota.parse(o, "antigravity")!!.gauges
        assertEquals(listOf(7 * 24 * 60, 300, 7 * 24 * 60, null), gauges.map { it.windowMinutes })
    }

    @Test
    fun antigravity_parses_groups_descriptions_unused_windows_and_credits() {
        val o = org.json.JSONObject(
            """{
                "hasData": true,
                "tierName": "Antigravity",
                "paidTierName": "Google AI Pro",
                "aiCredits": 17,
                "aiCreditsMinimum": 50,
                "models": [
                    {
                        "modelId": "gemini-5h",
                        "displayName": "Gemini Models · Five Hour Limit Remaining",
                        "window": "5h",
                        "groupName": "Gemini Models",
                        "groupDescription": "Models within this group: Gemini 4 Neon, Gemini 4 Hydrogen",
                        "remainingFraction": 0.79,
                        "resetAt": "2026-11-24T09:20:39+00:00"
                    },
                    {
                        "modelId": "gemini-weekly",
                        "displayName": "Gemini Models · Weekly Limit Remaining",
                        "window": "weekly",
                        "groupName": "Gemini Models",
                        "groupDescription": "Models within this group: Gemini 4 Neon, Gemini 4 Hydrogen",
                        "remainingFraction": 0.94,
                        "resetAt": "2026-12-01T04:20:39+00:00"
                    },
                    {
                        "modelId": "3p-5h",
                        "displayName": "Claude and GPT models · Five Hour Limit Remaining",
                        "window": "5h",
                        "groupName": "Claude and GPT models",
                        "groupDescription": "Models within this group: Claude Opus 5.5, GPT-OSS 120B",
                        "remainingFraction": 1.0
                    },
                    {
                        "modelId": "gemini-argon-wtu-weekly",
                        "displayName": "Gemini 4 Argon Weekly Limit",
                        "window": "weekly",
                        "groupName": "Gemini 4 Argon",
                        "remainingFraction": 0.71,
                        "resetAt": "2026-12-01T04:20:39+00:00"
                    }
                ]
            }""",
        )

        val quota = Quota.parse(o, "antigravity")!!
        assertEquals("Google AI Pro", quota.planType)
        assertEquals(17L, quota.aiCredits)
        assertEquals(50L, quota.aiCreditsMinimum)
        assertEquals(4, quota.gauges.size)

        val g0 = quota.gauges[0]
        assertEquals("Gemini Models", g0.group)
        assertEquals("Gemini 4 Neon, Gemini 4 Hydrogen", g0.groupDescription)
        assertEquals("Gemini Models · 5h", g0.name)
        assertEquals(300, g0.windowMinutes)
        assertEquals(0.21, g0.usage, 1e-9)

        val g2 = quota.gauges[2]
        assertEquals("Claude and GPT models", g2.group)
        assertEquals("Claude Opus 5.5, GPT-OSS 120B", g2.groupDescription)
        assertEquals("Claude and GPT models · 5h", g2.name)
        assertNull(g2.resetAtMs)
        assertEquals(0.0, g2.usage, 1e-9)

        val g3 = quota.gauges[3]
        assertEquals("Gemini 4 Argon", g3.group)
        assertEquals("Gemini 4 Argon · 7d", g3.name)
        assertEquals(7 * 24 * 60, g3.windowMinutes)
    }
}
