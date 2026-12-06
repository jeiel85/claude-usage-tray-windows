package io.github.jeiel85.claudeusage.domain

import io.github.jeiel85.claudeusage.net.CodexCredits
import io.github.jeiel85.claudeusage.net.ConsoleCredits
import io.github.jeiel85.claudeusage.net.Gauge
import io.github.jeiel85.claudeusage.net.ProviderUsage
import io.github.jeiel85.claudeusage.net.Quota
import io.github.jeiel85.claudeusage.net.TodayTotals
import io.github.jeiel85.claudeusage.net.UsageSnapshot

/** What the app knows about one paired PC right now. [snapshot] is the last one received (maybe cached). */
data class PcView(
    val pcId: String,
    val pcName: String,
    val online: Boolean,
    val snapshot: UsageSnapshot?,
    val receivedAtMs: Long?,
)

/** One PC's contribution to an account card. */
data class AccountDevice(
    val pcId: String,
    val pcName: String,
    val online: Boolean,
    val observedAtMs: Long,
    val today: TodayTotals?,
    val errorKind: String,
)

/**
 * One account as the user thinks of it: every PC that reported the same provider + account hash.
 *
 * [quota] is account-level (the provider's server says the same thing to every PC), so it is not
 * summed — the freshest observation wins, and [quotaFromPcName] says which PC it came from.
 * [today] is device-level (tokens spent on each PC), so it IS summed across the PCs.
 */
data class AccountCard(
    val key: String,
    val provider: String,
    val accountScoped: Boolean,
    val label: String,
    val planType: String,
    val quota: Quota?,
    val gauges: List<Gauge>,
    val quotaObservedAtMs: Long?,
    val quotaFromPcName: String?,
    val devices: List<AccountDevice>,
    val today: TodayTotals?,
    /** Console credits (#365) from the freshest PC that sends them — only a PC connected to Console does. */
    val consoleCredits: ConsoleCredits? = null,
    /** Codex credit balance (#365) from the freshest PC that read it (Direct API only). */
    val codexCredits: CodexCredits? = null,
)

object AccountAggregator {

    private val PROVIDER_ORDER = listOf("claude", "codex", "opencode", "100milionseek", "antigravity")

    /**
     * Credits older than this are left off the card (#367). A running PC re-reads Console credits every 10 minutes and
     * Codex credits with each usage refresh, so a day covers a PC switched off overnight; an older value is a PC that has
     * been off longer, or one that stopped reading credits before the phone heard about it.
     */
    const val CREDITS_MAX_AGE_MS = 24L * 60 * 60 * 1000

    /**
     * Input : every paired PC with its latest snapshot, and the current time
     * Output: account cards, Claude → Codex → OpenCode → Antigravity, then by label
     * Key logic:
     * - Group by (provider, accountHash). The PC only sends a SHA-256 of the account id, so two PCs on
     *   one account collide on purpose and two accounts never do. When a PC couldn't identify the
     *   account it mixes its own pcId into the hash ("device" scope), so such PCs stay separate
     *   instead of being lumped together as one unknown account.
     * - Quota: newest observation that actually has data. A PC whose API call failed (rate limit,
     *   offline) still sends an entry without data; it must not blank out a good value from another PC.
     * - Gauges are evaluated at [nowMs]: a window whose reset time passed shows 0 (see [Gauge.effective]).
     */
    fun aggregate(pcs: List<PcView>, nowMs: Long, todayDate: String = localDate(nowMs)): List<AccountCard> {
        data class Seen(val pc: PcView, val usage: ProviderUsage)

        val groups = LinkedHashMap<String, MutableList<Seen>>()
        for (pc in pcs) {
            val snapshot = pc.snapshot ?: continue
            for (usage in snapshot.providers) {
                groups.getOrPut("${usage.provider}|${usage.accountHash}") { mutableListOf() } += Seen(pc, usage)
            }
        }

        return groups.map { (key, seen) ->
            val provider = seen.first().usage.provider
            val withQuota = seen
                .filter { it.usage.quota?.hasData == true }
                .maxByOrNull { it.usage.quota?.observedAtMs ?: it.usage.observedAtMs }
            val newest = seen.maxBy { it.usage.observedAtMs }
            val label = seen.sortedByDescending { it.usage.observedAtMs }
                .map { it.usage.accountLabel }.firstOrNull { it.isNotBlank() } ?: ""
            val quota = withQuota?.usage?.quota
            val devices = seen
                .sortedWith(compareBy<Seen> { it.pc.pcName.lowercase() }.thenBy { it.pc.pcId })
                .map {
                    AccountDevice(it.pc.pcId, it.pc.pcName, it.pc.online, it.usage.observedAtMs, it.usage.today, it.usage.errorKind)
                }
            // Credits are read by some PCs only (Console needs that PC's web session, Codex credits the Direct
            // API), so the freshest quota above may lack them while another PC has them: pick them on their own.
            // Only from the last [CREDITS_MAX_AGE_MS] (#367): a PC that stopped reading them (Console disconnected) and
            // then went off leaves its cached snapshot behind, and nothing newer would ever replace that amount.
            // Compared by when the credits were read (a PC may carry an older quota with credits it just read).
            fun <T> freshest(pick: (Quota) -> T?): T? = seen
                .mapNotNull { s ->
                    s.usage.quota?.let { q -> pick(q)?.let { it to (q.creditsObservedAtMs ?: q.observedAtMs ?: s.usage.observedAtMs) } }
                }
                .filter { nowMs - it.second <= CREDITS_MAX_AGE_MS }
                .maxByOrNull { it.second }?.first
            // Only today's totals: an offline PC's cached snapshot can still carry yesterday's (PC-local date).
            val today = devices.mapNotNull { it.today }.filter { it.date == todayDate }.reduceOrNull { a, b -> a + b }
            AccountCard(
                key = key,
                provider = provider,
                accountScoped = newest.usage.isAccountScoped,
                label = label,
                planType = quota?.planType?.takeIf { it.isNotBlank() }
                    ?: seen.mapNotNull { it.usage.quota?.planType?.takeIf(String::isNotBlank) }.firstOrNull() ?: "",
                quota = quota,
                gauges = quota?.gauges?.map { it.effective(nowMs) } ?: emptyList(),
                quotaObservedAtMs = withQuota?.let { it.usage.quota?.observedAtMs ?: it.usage.observedAtMs },
                quotaFromPcName = withQuota?.pc?.pcName,
                devices = devices,
                today = today,
                consoleCredits = freshest { it.consoleCredits },
                codexCredits = freshest { it.codexCredits },
            )
        }.sortedWith(
            compareBy<AccountCard> { PROVIDER_ORDER.indexOf(it.provider).let { i -> if (i < 0) Int.MAX_VALUE else i } }
                .thenBy { it.provider }
                .thenBy { if (it.accountScoped) 0 else 1 }
                .thenBy { it.label.lowercase() }
                .thenBy { it.key },
        )
    }

    /** The phone's local date as yyyy-MM-dd — PCs report theirs the same way. */
    fun localDate(nowMs: Long): String =
        java.time.Instant.ofEpochMilli(nowMs).atZone(java.time.ZoneId.systemDefault()).toLocalDate().toString()

    /**
     * Input : an aggregated card
     * Output: the PCs whose latest report says the service rejected their key (#320), in card order
     * Key logic: the PC drops the value then (it will not come back until the key is entered again), so the card
     * says which PC needs attention instead of looking merely stale.
     */
    fun authFailedOn(card: AccountCard): List<AccountDevice> =
        card.devices.filter { it.errorKind == ProviderUsage.ERROR_AUTH_FAILED }

    /**
     * Input : an aggregated card
     * Output: whether it has anything to show — a gauge, today's tokens, a credits line (#326, #365) or a
     *         rejected key to fix (#320)
     * Key logic: a card with none of these (a provider the PC sees but cannot read: signed-out OpenCode,
     * Antigravity without quota) is only "no quota yet" plus PC chips, so the Accounts tab leaves it out.
     * The PCs tab still lists every PC.
     */
    fun hasUsage(card: AccountCard): Boolean =
        card.gauges.isNotEmpty() ||
            (card.today?.totalTokens ?: 0L) > 0L ||
            !card.quota?.extraCreditsLabel.isNullOrBlank() ||
            card.quota?.aiCredits != null ||
            card.consoleCredits != null ||
            card.codexCredits != null ||
            authFailedOn(card).isNotEmpty()

    /** The bar the summary chip shows: the most used window of the card (what will run out first). */
    fun headline(card: AccountCard): Gauge? = card.gauges.maxByOrNull { it.usage }
}
