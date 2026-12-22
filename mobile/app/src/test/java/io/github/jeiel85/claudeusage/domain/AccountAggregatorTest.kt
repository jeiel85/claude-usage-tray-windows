package io.github.jeiel85.claudeusage.domain

import io.github.jeiel85.claudeusage.net.CodexCredits
import io.github.jeiel85.claudeusage.net.ConsoleCredits
import io.github.jeiel85.claudeusage.net.Gauge
import io.github.jeiel85.claudeusage.net.GaugeKind
import io.github.jeiel85.claudeusage.net.ProviderUsage
import io.github.jeiel85.claudeusage.net.Quota
import io.github.jeiel85.claudeusage.net.TodayTotals
import io.github.jeiel85.claudeusage.net.UsageSnapshot
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * The requirement from #220: three PCs, two on account A and one on account B → two account cards,
 * the first listing both PCs. Quota is account-level (freshest wins), tokens are per PC (summed).
 */
class AccountAggregatorTest {

    private val now = 10_000_000L

    private companion object {
        const val TODAY = "2026-11-14"
    }
    private val hashA = "a".repeat(64)
    private val hashB = "b".repeat(64)

    private fun quota(usage: Double, observedAt: Long, hasData: Boolean = true) = Quota(
        hasData = hasData,
        observedAtMs = observedAt,
        planType = "max",
        gauges = listOf(Gauge(GaugeKind.SHORT, "", usage, now + 3_600_000, 300)),
        extraCreditsLabel = "",
    )

    private fun usage(
        hash: String,
        observedAt: Long,
        quota: Quota?,
        tokens: Long = 0,
        scope: String = ProviderUsage.SCOPE_ACCOUNT,
        provider: String = "claude",
        label: String = "",
        tokenDate: String = TODAY,
    ) = ProviderUsage(
        provider, hash, scope, label, observedAt, "", quota,
        if (tokens > 0) TodayTotals(tokenDate, tokens, 0, 0, 0, 1, 1) else null,
    )

    private fun pc(id: String, name: String, vararg providers: ProviderUsage, online: Boolean = true) =
        PcView(id, name, online, UsageSnapshot(id, name, "1.53.0", now, providers.toList()), now)

    /** While its API is blocked a PC repeats the last quota with the old reset time (#375): the card shows 0 %, not the ended window. */
    @Test
    fun window_that_ended_while_the_pc_was_blocked_shows_zero() {
        val old = quota(0.90, now - 3_000_000).copy(gauges = listOf(Gauge(GaugeKind.SHORT, "", 0.90, now - 60_000, 300)))
        val blocked = usage(hashA, now - 5_000, old).copy(errorKind = "rate_limited")
        val card = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(pc("p1", "HOME", blocked))).single()
        assertEquals(0.0, card.gauges.single().usage, 0.0)
        assertNull(card.gauges.single().resetAtMs)
    }

    @Test
    fun three_pcs_two_accounts_make_two_cards() {
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = 
            listOf(
                pc("p1", "HOME", usage(hashA, now - 60_000, quota(0.30, now - 60_000), tokens = 100, label = "Me")),
                pc("p2", "WORK", usage(hashA, now - 10_000, quota(0.35, now - 10_000), tokens = 50)),
                pc("p3", "LAPTOP", usage(hashB, now - 5_000, quota(0.80, now - 5_000), tokens = 7)),
            ),
        )
        assertEquals(2, cards.size)
        val a = cards.first { it.key.endsWith(hashA) }
        assertEquals(listOf("HOME", "WORK"), a.devices.map { it.pcName })
        // Account-level quota: the freshest PC's value, not a sum.
        assertEquals(0.35, a.gauges.single().usage, 1e-9)
        assertEquals("WORK", a.quotaFromPcName)
        // Device-level tokens: summed.
        assertEquals(150L, a.today!!.inputTokens)
        assertEquals("Me", a.label)
        val b = cards.first { it.key.endsWith(hashB) }
        assertEquals(listOf("LAPTOP"), b.devices.map { it.pcName })
    }

    @Test
    fun a_pc_without_data_does_not_blank_out_another_pcs_quota() {
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = 
            listOf(
                pc("p1", "HOME", usage(hashA, now - 120_000, quota(0.5, now - 120_000))),
                pc("p2", "WORK", usage(hashA, now - 1_000, quota(0.0, now - 1_000, hasData = false))),
            ),
        )
        assertEquals(0.5, cards.single().gauges.single().usage, 1e-9)
        assertEquals("HOME", cards.single().quotaFromPcName)
    }

    @Test
    fun unknown_accounts_stay_separate_per_pc() {
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = 
            listOf(
                pc("p1", "HOME", usage("c".repeat(64), now, null, scope = ProviderUsage.SCOPE_DEVICE, provider = "antigravity")),
                pc("p2", "WORK", usage("d".repeat(64), now, null, scope = ProviderUsage.SCOPE_DEVICE, provider = "antigravity")),
            ),
        )
        assertEquals(2, cards.size)
        assertTrue(cards.none { it.accountScoped })
        assertNull(cards[0].quota)
    }

    @Test
    fun providers_are_ordered_claude_codex_opencode_antigravity() {
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = 
            listOf(
                pc(
                    "p1", "HOME",
                    usage("1".repeat(64), now, null, provider = "antigravity"),
                    usage("2".repeat(64), now, null, provider = "codex"),
                    usage("3".repeat(64), now, null, provider = "claude"),
                ),
            ),
        )
        assertEquals(listOf("claude", "codex", "antigravity"), cards.map { it.provider })
    }

    @Test
    fun deepseek_card_sits_between_opencode_and_antigravity() {
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs =
            listOf(
                pc(
                    "p1", "HOME",
                    usage("1".repeat(64), now, null, provider = "antigravity"),
                    usage("2".repeat(64), now, null, provider = "100milionseek"),
                    usage("3".repeat(64), now, null, provider = "opencode"),
                    usage("4".repeat(64), now, null, provider = "claude"),
                ),
            ),
        )
        assertEquals(listOf("claude", "opencode", "100milionseek", "antigravity"), cards.map { it.provider })
        assertEquals("DeepSeek", io.github.jeiel85.claudeusage.ui.providerName("100milionseek"))
    }

    @Test
    fun passed_reset_is_shown_as_zero() {
        val expired = Quota(true, now - 10, "", listOf(Gauge(GaugeKind.SHORT, "", 0.9, now - 1, 300)), "")
        val card = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(pc("p1", "HOME", usage(hashA, now, expired)))).single()
        assertEquals(0.0, card.gauges.single().usage, 0.0)
        // A window at 0% is still something to show: only cards with nothing at all are hidden (#326).
        assertTrue(AccountAggregator.hasUsage(card))
    }

    @Test
    fun cards_without_gauges_tokens_or_credits_are_hidden() {
        val noData = quota(0.0, now, hasData = false)
        val credits = Quota(true, now, "", emptyList(), "$5.00 extra")
        val agCreditsOnly = Quota(true, now, "Google AI Pro", emptyList(), "", aiCredits = 0L, aiCreditsMinimum = 50L)
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(
            pc(
                "p1", "HOME",
                usage(hashA, now, quota(0.4, now), provider = "claude"),
                usage(hashA, now, null, provider = "opencode", scope = ProviderUsage.SCOPE_DEVICE),
                usage(hashA, now, noData, provider = "antigravity", scope = ProviderUsage.SCOPE_DEVICE),
                usage(hashA, now, null, tokens = 20, provider = "codex"),
                usage(hashB, now, credits, provider = "claude"),
                usage(hashB, now, agCreditsOnly, provider = "antigravity", scope = ProviderUsage.SCOPE_DEVICE),
            ),
        ))
        assertEquals(6, cards.size)
        val shown = cards.filter(AccountAggregator::hasUsage).map { "${it.provider}|${it.key.substringAfter('|').take(1)}" }
        assertEquals(listOf("claude|a", "claude|b", "codex|a", "antigravity|b"), shown)
    }

    /**
     * #320: a PC whose key the service rejected sends errorKind "auth_failed" and no value. The card stays visible
     * and names that PC — otherwise it vanished (no gauge) or looked merely stale, with no hint of what to fix.
     */
    @Test
    fun rejected_key_keeps_the_card_and_names_the_pc() {
        fun rejected(hash: String) = ProviderUsage("100milionseek", hash, ProviderUsage.SCOPE_ACCOUNT, "", now, "auth_failed", null, null)
        fun failed(hash: String) = ProviderUsage("100milionseek", hash, ProviderUsage.SCOPE_ACCOUNT, "", now, "source_error", null, null)
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(
            pc("p1", "HOME", rejected(hashA)),
            pc("p2", "WORK", usage(hashA, now - 60_000, quota(0.5, now - 60_000), provider = "100milionseek")),
            pc("p3", "LAPTOP", failed(hashB)),
        ))
        val withA = cards.single { it.key.endsWith(hashA) }
        assertEquals(listOf("HOME"), AccountAggregator.authFailedOn(withA).map { it.pcName })
        assertTrue(AccountAggregator.hasUsage(withA))

        // Only a rejection is something to fix: a temporary failure with nothing to show stays hidden.
        val withB = cards.single { it.key.endsWith(hashB) }
        assertTrue(AccountAggregator.authFailedOn(withB).isEmpty())
        assertFalse(AccountAggregator.hasUsage(withB))
    }

    /**
     * #365: only the PC connected to Console sends Console credits. The card takes its gauges from the freshest
     * quota (another PC) but still shows the credits, and a card with credits alone is not hidden.
     */
    @Test
    fun credits_come_from_the_pc_that_has_them_even_when_another_quota_is_fresher() {
        val credits = ConsoleCredits(5780, 10000, 2, "USD", now + 86_400_000, now - 86_400_000)
        val old = credits.copy(remainingMinor = 9000)
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(
            pc("p1", "HOME", usage(hashA, now - 60_000, quota(0.30, now - 60_000).copy(consoleCredits = credits))),
            pc("p2", "WORK", usage(hashA, now - 10_000, quota(0.35, now - 10_000))),
            pc("p3", "OLD", usage(hashA, now - 600_000, quota(0.10, now - 600_000).copy(consoleCredits = old))),
        ))
        val card = cards.single()
        assertEquals(0.35, card.gauges.single().usage, 1e-9)
        assertEquals("WORK", card.quotaFromPcName)
        assertEquals(credits, card.consoleCredits)
        assertNull(card.codexCredits)
    }

    /**
     * A PC whose quota read failed keeps its older quota but sends credits it just read: those credits are newer than
     * another PC's, even though that PC's quota is newer (PC backlog, PR #368 review).
     */
    @Test
    fun credits_are_compared_by_when_they_were_read() {
        val fresh = CodexCredits(3.0, unlimited = false)
        val older = CodexCredits(8.0, unlimited = false)
        val cards = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(
            pc("p1", "KEPT", usage(hashA, now - 10_000,
                quota(0.30, now - 7_200_000).copy(codexCredits = fresh, creditsObservedAtMs = now - 10_000))),
            pc("p2", "OTHER", usage(hashA, now - 3_600_000,
                quota(0.35, now - 3_600_000).copy(codexCredits = older, creditsObservedAtMs = now - 3_600_000))),
        ))
        val card = cards.single()
        assertEquals("OTHER", card.quotaFromPcName)
        assertEquals(fresh, card.codexCredits)
    }

    /**
     * #367: a PC that stopped sending Console credits (disconnected) and then went off leaves a cached snapshot that
     * still carries them. Nothing newer replaces that value, so past a day it is dropped instead of shown for ever.
     */
    @Test
    fun credits_from_a_snapshot_older_than_a_day_are_dropped() {
        val dayAgo = now - AccountAggregator.CREDITS_MAX_AGE_MS
        val credits = ConsoleCredits(5780, 10000, 2, "USD", now + 86_400_000, now - 86_400_000)
        val codex = CodexCredits(12.5, unlimited = false)
        fun card(observedAt: Long) = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(
            pc("p1", "HOME", usage(hashA, now - 10_000, quota(0.35, now - 10_000))),
            pc("p2", "OFF", usage(hashA, observedAt, quota(0.10, observedAt).copy(consoleCredits = credits, codexCredits = codex)),
                online = false),
        )).single()

        val justInside = card(dayAgo)
        assertEquals(credits, justInside.consoleCredits)
        assertEquals(codex, justInside.codexCredits)

        val stale = card(dayAgo - 1)
        assertNull(stale.consoleCredits)
        assertNull(stale.codexCredits)
        // The gauges still come from the fresh PC; only the stale credits went.
        assertEquals(0.35, stale.gauges.single().usage, 1e-9)
    }

    @Test
    fun a_card_with_only_credits_is_shown() {
        val creditsOnly = Quota(true, now, "", emptyList(), "", codexCredits = CodexCredits(3.0, unlimited = false))
        val card = AccountAggregator.aggregate(todayDate = TODAY, nowMs = now, pcs = listOf(
            pc("p1", "HOME", usage(hashA, now, creditsOnly, provider = "codex")),
        )).single()
        assertTrue(AccountAggregator.hasUsage(card))
    }
}

class AccountAggregatorDateTest {
    @Test
    fun yesterdays_tokens_from_an_offline_pc_are_not_added_to_today() {
        val hash = "e".repeat(64)
        fun usage(tokens: Long, date: String) = ProviderUsage(
            "claude", hash, ProviderUsage.SCOPE_ACCOUNT, "", 1L, "", null, TodayTotals(date, tokens, 0, 0, 0, 1, 1),
        )
        val pcs = listOf(
            PcView("p1", "HOME", true, UsageSnapshot("p1", "HOME", "", 1L, listOf(usage(100, "2026-11-14"))), 1L),
            PcView("p2", "WORK", false, UsageSnapshot("p2", "WORK", "", 1L, listOf(usage(900, "2026-11-13"))), 1L),
        )
        val card = AccountAggregator.aggregate(pcs, nowMs = 2L, todayDate = "2026-11-14").single()
        assertEquals(100L, card.today!!.inputTokens)
        assertEquals(2, card.devices.size)
    }
}
