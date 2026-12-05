package io.github.jeiel85.claudeusage.data

/**
 * PC names on one line (#271): the name a PC sends and the alias typed on this phone. Same rules as the PC's
 * `PcName.Clean` — trimmed, whitespace and control characters folded into single spaces, cut without
 * splitting an emoji — so a name shows the same on every screen and never breaks a notification line.
 */
object PcNames {
    /** Longest alias the rename dialog accepts; the PC's own setting has the same limit. */
    const val MAX_ALIAS = 32

    /** Longest name accepted from a PC. */
    const val MAX_RECEIVED = 64

    /** A PC's stored name and the PC-clock time ([atMs], 0 = unknown) of the newest message that carried it. */
    data class Stamped(val name: String, val atMs: Long)

    /**
     * Input : the stored name, a name the PC sent (already [clean]ed) and when the PC sent it (its clock; 0 = unknown)
     * Output: what to store now, or null to keep [stored] as it is
     * 핵심 로직: live snapshots and pushes both carry the name (#271) and can arrive out of order — a push delayed in the
     *           distributor can come after a snapshot that already has the new name (#274). Only a message at least as new
     *           as the last one applied may change it. The time also moves on when the name is unchanged: otherwise, after
     *           A → B → A, a late B from between the two would win against the older stamp of the second A.
     *           A message without a time (older PCs) applies as before but leaves the stamp alone.
     */
    fun next(stored: Stamped, sentName: String, sentAtMs: Long): Stamped? = when {
        sentAtMs <= 0L -> if (sentName != stored.name) stored.copy(name = sentName) else null
        sentAtMs < stored.atMs -> null
        sentName == stored.name && sentAtMs == stored.atMs -> null
        else -> Stamped(sentName, sentAtMs)
    }

    /** null for a blank name. */
    fun clean(name: String?, maxLength: Int = MAX_RECEIVED): String? {
        if (name.isNullOrBlank()) return null
        val sb = StringBuilder(name.length)
        var pendingSpace = false
        for (ch in name) {
            if (ch.isWhitespace() || ch.isISOControl()) {
                pendingSpace = sb.isNotEmpty()
                continue
            }
            if (pendingSpace) sb.append(' ')
            pendingSpace = false
            sb.append(ch)
        }
        if (sb.length <= maxLength) return sb.toString()
        var cut = maxLength
        if (Character.isHighSurrogate(sb[cut - 1])) cut--
        return sb.substring(0, cut).trimEnd()
    }
}
