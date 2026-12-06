package io.github.jeiel85.claudeusage.push

import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/** A late, older alert for the same account and window doesn't replace the newer one in the shade (PR #368 review). */
class ReplaceOrderTest {

    private val now = 1_800_000_000_000L
    private val tag = "acct|claude-usage-short"

    @Test
    fun an_older_alert_arriving_late_does_not_replace_the_newer_one() {
        val (shown90, json) = ReplaceOrder.check(null, tag, tsMs = now - 1_000, nowMs = now)
        assertTrue(shown90)
        // The 75% alert was sent earlier but delivered after the 90% one.
        val (shown75, _) = ReplaceOrder.check(json, tag, tsMs = now - 60_000, nowMs = now + 500)
        assertFalse(shown75)
    }

    @Test
    fun a_newer_alert_replaces_and_other_tags_are_independent() {
        val (_, json) = ReplaceOrder.check(null, tag, tsMs = now - 60_000, nowMs = now)
        val (newer, json2) = ReplaceOrder.check(json, tag, tsMs = now, nowMs = now + 500)
        assertTrue(newer)
        assertTrue(ReplaceOrder.check(json2, "acct|claude-usage-long", tsMs = now - 120_000, nowMs = now + 600).first)
        // Messages without a tag are never held back.
        assertTrue(ReplaceOrder.check(json2, null, tsMs = 0, nowMs = now + 700).first)
    }

    @Test
    fun remembered_times_expire_with_the_push_ttl() {
        val (_, json) = ReplaceOrder.check(null, tag, tsMs = now, nowMs = now)
        val later = now + ReplaceOrder.KEEP_MS + 1
        assertTrue(ReplaceOrder.check(json, tag, tsMs = now - 1, nowMs = later).first)
    }

    @Test
    fun broken_storage_is_treated_as_empty() {
        assertTrue(ReplaceOrder.check("not json", tag, tsMs = now, nowMs = now).first)
    }
}
