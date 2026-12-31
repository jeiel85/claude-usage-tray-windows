package io.github.jeiel85.claudeusage.domain

import kotlin.math.abs
import kotlin.math.roundToInt

enum class PaceKind { MEASURING, UNDER, ON_PACE, OVER }

/**
 * Usage against the time that has passed in its window (#403) — the same judgement and wording as the PC popup
 * (`GaugePace` in ClaudeUsageTray), so both say the same thing about the same number. [points] is the gap in
 * percentage points.
 */
data class Pace(val kind: PaceKind, val points: Int) {
    companion object {
        /** Under half a point apart counts as the same speed. */
        private const val TOLERANCE = 0.005

        /** Too early to tell in the first sixtieth of a window (5 minutes of 5 hours): one request would read as "far ahead". */
        private const val SETTLED_AFTER = 1.0 / 60

        /** Null when the window's length or reset time is unknown: there is nothing to compare with. */
        fun of(usage: Double, timeProgress: Double?): Pace? {
            val time = timeProgress?.coerceIn(0.0, 1.0) ?: return null
            if (time < SETTLED_AFTER) return Pace(PaceKind.MEASURING, 0)
            val ahead = usage.coerceIn(0.0, 1.0) - time
            val kind = when {
                ahead > TOLERANCE -> PaceKind.OVER
                ahead < -TOLERANCE -> PaceKind.UNDER
                else -> PaceKind.ON_PACE
            }
            return Pace(kind, (abs(ahead) * 100).roundToInt())
        }
    }
}
