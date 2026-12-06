package io.github.jeiel85.claudeusage.push

import android.content.Context
import io.github.jeiel85.claudeusage.R
import java.time.Duration
import java.time.Instant
import java.time.OffsetDateTime
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

/**
 * Alert bodies in this phone's time zone (#265). The PC writes "Resets at 15:30" in its own local time, which is
 * wrong on a phone in another zone (travel). Usage and early-exhaustion alerts also carry those times with the PC's
 * UTC offset ([PushMessage.resetAt], [PushMessage.depletionAt]); when this phone reads them at a different offset the
 * body is rebuilt here, in the phone's zone and language. When the offsets match, the PC's body is kept as is — the
 * same text the PC showed, in the PC's language like the title. Alerts without the times (older PCs) keep theirs too.
 * The formats mirror the PC's `UsageCalculator.FormatClockStamp`/`FormatRemaining`.
 */
object PushLocalTime {

    /** [message] with its body in this phone's zone (or unchanged). For the shade and the notification center alike. */
    fun localized(context: Context, message: PushMessage): PushMessage {
        val body = body(message, Instant.now(), ZoneId.systemDefault(),
            resets = { clock, left -> context.getString(R.string.push_body_resets, clock, left) },
            exhaustion = { depletion, reset -> context.getString(R.string.push_body_exhaustion, depletion, reset) },
            rateLimit = { resets -> context.getString(R.string.push_body_rate_limit, resets) },
        ) ?: return message
        return message.copy(body = body)
    }

    /**
     * Input : a message, now, this phone's zone, and the two body templates
     * Output: the body to show instead of the PC's, or null to keep the PC's
     * Key logic: only usage and rate-limit (a future reset) and exhaustion (depletion + reset) bodies are made of these
     *   times, and only a different offset at that instant changes the clock the user would read.
     */
    internal fun body(
        message: PushMessage,
        now: Instant,
        zone: ZoneId,
        resets: (clock: String, remaining: String) -> String,
        exhaustion: (depletion: String, reset: String) -> String,
        rateLimit: (resets: String) -> String = { it },
    ): String? {
        val reset = message.resetAt ?: return null
        fun resetsHere(): String? {
            val at = reset.toInstant()
            return if (!at.isAfter(now) || !differs(reset, zone)) null
            else resets(clock(at, now, zone), remaining(Duration.between(now, at)))
        }
        return when (message.category) {
            "usage" -> resetsHere()
            "rate_limit" -> resetsHere()?.let(rateLimit)
            "exhaustion" -> {
                val depletion = message.depletionAt ?: return null
                if (!differs(reset, zone) && !differs(depletion, zone)) null
                else exhaustion(clock(depletion.toInstant(), now, zone), clock(reset.toInstant(), now, zone))
            }
            else -> null
        }
    }

    /** Whether this phone reads [at] at another UTC offset than the PC that wrote it. */
    internal fun differs(at: OffsetDateTime, zone: ZoneId): Boolean = zone.rules.getOffset(at.toInstant()) != at.offset

    /** "HH:mm" today (this phone's date), otherwise "MM/dd HH:mm". */
    internal fun clock(at: Instant, now: Instant, zone: ZoneId): String {
        val local = at.atZone(zone)
        return local.format(if (local.toLocalDate() == now.atZone(zone).toLocalDate()) TODAY else OTHER_DAY)
    }

    /** "9m 05s" · "42m" · "3h 12m" · "2d 4h" — the PC's reset label notation. */
    internal fun remaining(d: Duration): String {
        val totalMinutes = d.toMinutes()
        return when {
            totalMinutes < 10 -> "${totalMinutes}m ${String.format(Locale.ROOT, "%02d", d.seconds % 60)}s"
            totalMinutes < 60 -> "${totalMinutes}m"
            d.toHours() < 24 -> "${d.toHours()}h ${totalMinutes % 60}m"
            else -> "${d.toDays()}d ${d.toHours() % 24}h"
        }
    }

    private val TODAY = DateTimeFormatter.ofPattern("HH:mm", Locale.ROOT)
    private val OTHER_DAY = DateTimeFormatter.ofPattern("MM/dd HH:mm", Locale.ROOT)
}
