package io.github.jeiel85.claudeusage.push

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.io.File
import java.time.Duration
import java.time.Instant
import java.time.ZoneId

/**
 * Alert times in the phone's own zone and newer thresholds replacing older ones (#265), against the PC fixture
 * `push-message.v1.json` (reset 15:30+09:00, sent 03:00Z = 12:00 in Seoul).
 */
class PushLocalTimeTest {

    private fun fixture(name: String): String {
        val candidates = listOf(File("../../docs/mobile-protocol/$name"), File("docs/mobile-protocol/$name"))
        return candidates.first { it.exists() }.readText(Charsets.UTF_8)
    }

    private val message = PushMessage.parse(fixture("push-message.v1.json"))
    private val sent = Instant.parse("2026-11-14T03:00:00Z")
    private val resets = { clock: String, left: String -> "R $clock $left" }
    private val exhaustion = { depletion: String, reset: String -> "E $depletion $reset" }

    @Test
    fun fixture_carries_the_new_fields() {
        assertEquals("usage|claude|short", message.replaceKey)
        assertEquals("2026-11-14T15:30+09:00", message.resetAt.toString())
        assertNull(message.depletionAt)
    }

    @Test
    fun same_zone_keeps_the_pc_body() {
        assertNull(PushLocalTime.body(message, sent, ZoneId.of("Asia/Seoul"), resets, exhaustion))
        // Another zone with the same offset reads the same clock: nothing to change either.
        assertNull(PushLocalTime.body(message, sent, ZoneId.of("Asia/Tokyo"), resets, exhaustion))
    }

    @Test
    fun another_zone_gets_its_own_clock() {
        // 06:30Z: 22:30 the previous evening in Los Angeles (PST, -8) — still "today" there (13 Nov 19:00 at send).
        assertEquals("R 22:30 3h 30m", PushLocalTime.body(message, sent, ZoneId.of("America/Los_Angeles"), resets, exhaustion))
        // London: 06:30, same date.
        assertEquals("R 06:30 3h 30m", PushLocalTime.body(message, sent, ZoneId.of("Europe/London"), resets, exhaustion))
        // Received later: the remaining time counts from the phone's now.
        assertEquals("R 06:30 30m", PushLocalTime.body(message, sent.plusSeconds(3 * 3600), ZoneId.of("Europe/London"), resets, exhaustion))
    }

    @Test
    fun rate_limit_reset_is_rebuilt_in_the_phone_zone() {
        val rateLimit = message.copy(category = "rate_limit", replaceKey = null)
        val wrap = { resets: String -> "L $resets" }
        assertEquals("L R 06:30 3h 30m", PushLocalTime.body(rateLimit, sent, ZoneId.of("Europe/London"), resets, exhaustion, wrap))
        assertNull(PushLocalTime.body(rateLimit, sent, ZoneId.of("Asia/Seoul"), resets, exhaustion, wrap))
        assertNull(PushLocalTime.body(rateLimit.copy(resetAt = null), sent, ZoneId.of("Europe/London"), resets, exhaustion, wrap))
    }

    @Test
    fun past_reset_or_missing_times_keep_the_pc_body() {
        val london = ZoneId.of("Europe/London")
        assertNull(PushLocalTime.body(message, Instant.parse("2026-11-14T07:00:00Z"), london, resets, exhaustion))
        assertNull(PushLocalTime.body(message.copy(resetAt = null), sent, london, resets, exhaustion))
        assertNull(PushLocalTime.body(message.copy(category = "weather"), sent, london, resets, exhaustion))
    }

    @Test
    fun exhaustion_uses_both_times() {
        val depletion = java.time.OffsetDateTime.parse("2026-11-14T14:10:00+09:00")
        val m = message.copy(category = "exhaustion", depletionAt = depletion)
        assertNull(PushLocalTime.body(m, sent, ZoneId.of("Asia/Seoul"), resets, exhaustion))
        assertEquals("E 05:10 06:30", PushLocalTime.body(m, sent, ZoneId.of("Europe/London"), resets, exhaustion))
        assertNull(PushLocalTime.body(m.copy(depletionAt = null), sent, ZoneId.of("Europe/London"), resets, exhaustion))
    }

    @Test
    fun another_day_shows_the_date() {
        val now = Instant.parse("2026-11-13T03:00:00Z")
        assertEquals("11/14 06:30", PushLocalTime.clock(message.resetAt!!.toInstant(), now, ZoneId.of("Europe/London")))
    }

    @Test
    fun remaining_matches_the_pc_notation() {
        assertEquals("9m 05s", PushLocalTime.remaining(Duration.ofSeconds(9 * 60 + 5)))
        assertEquals("42m", PushLocalTime.remaining(Duration.ofMinutes(42)))
        assertEquals("3h 12m", PushLocalTime.remaining(Duration.ofMinutes(192)))
        assertEquals("2d 4h", PushLocalTime.remaining(Duration.ofHours(52)))
    }

    @Test
    fun replace_tag_groups_by_account_and_window() {
        val tag = message.replaceTag
        assertEquals("${message.accountHash}|usage|claude|short", tag)
        // 50% then 90% for the same account and window: the same row.
        assertEquals(tag, message.copy(id = "other", title = "Claude 50%").replaceTag)
        // Another account, or another window, is its own row.
        assertNotEquals(tag, message.copy(accountHash = "other").replaceTag)
        assertNotEquals(tag, message.copy(replaceKey = "usage|claude|extra").replaceTag)
        // Without an account the sending PC scopes it; without a key (weather, older PCs) nothing is replaced.
        assertEquals("${message.pcId}|usage|claude|short", message.copy(accountHash = null).replaceTag)
        assertNull(message.copy(replaceKey = null).replaceTag)
    }
}
