package io.github.jeiel85.claudeusage.push

import org.json.JSONObject

/**
 * Keeps a late, older alert from replacing a newer one under the same [PushMessage.replaceTag] (PR #368 review).
 * Pushes can arrive out of order (#274); [EventDedupe] keys distinguish thresholds, so a delayed 75% alert would
 * otherwise overwrite the 90% warning already in the shade. Remembers the newest message time (`ts`, the PC's send
 * time) per tag; an older one is still kept in the notification center, it just isn't posted over the newer row.
 *
 * Pure logic with a JSON round-trip, so it is unit-tested on the JVM.
 */
object ReplaceOrder {
    /** Same as [EventDedupe.KEEP_MS]: a replaceable alert is not relevant longer than its push TTL. */
    const val KEEP_MS = EventDedupe.KEEP_MS
    private const val MAX_ENTRIES = 200

    /**
     * Input : stored JSON, the message's tag (null = not replaceable), its send time, now
     * Output: (post it?, JSON to store)
     */
    fun check(stored: String?, tag: String?, tsMs: Long, nowMs: Long): Pair<Boolean, String?> {
        if (tag == null) return true to stored
        val newest = parse(stored).filterValues { nowMs - it.second < KEEP_MS }
        val previous = newest[tag]?.first
        if (previous != null && tsMs < previous) return false to serialize(newest)
        val kept = (newest + (tag to (tsMs to nowMs))).entries
            .sortedBy { it.value.second }
            .takeLast(MAX_ENTRIES)
            .associate { it.key to it.value }
        return true to serialize(kept)
    }

    /** tag → (newest message time, when it was seen). */
    private fun parse(json: String?): Map<String, Pair<Long, Long>> = try {
        val o = JSONObject(json ?: "{}")
        o.keys().asSequence().mapNotNull { k ->
            o.optJSONObject(k)?.let { e -> k to (e.optLong("ts") to e.optLong("at")) }
        }.toMap()
    } catch (_: Exception) {
        emptyMap()
    }

    private fun serialize(entries: Map<String, Pair<Long, Long>>): String =
        JSONObject().apply { entries.forEach { (k, v) -> put(k, JSONObject().put("ts", v.first).put("at", v.second)) } }.toString()
}
