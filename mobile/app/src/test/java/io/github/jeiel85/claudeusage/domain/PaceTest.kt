package io.github.jeiel85.claudeusage.domain

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

/** #403: the phone judges the pace exactly like the PC popup (`GaugePartsTests` checks the PC side). */
class PaceTest {
    @Test
    fun compares_usage_with_elapsed_time() {
        assertEquals(Pace(PaceKind.UNDER, 13), Pace.of(0.42, 0.55))
        assertEquals(Pace(PaceKind.OVER, 17), Pace.of(0.37, 0.20))
        assertEquals(PaceKind.ON_PACE, Pace.of(0.503, 0.5)?.kind)
        assertEquals(PaceKind.ON_PACE, Pace.of(0.497, 0.5)?.kind)
    }

    @Test
    fun usage_over_the_limit_counts_as_full() = assertEquals(Pace(PaceKind.OVER, 50), Pace.of(1.4, 0.5))

    @Test
    fun does_not_judge_the_first_minutes_or_an_unknown_window() {
        assertEquals(PaceKind.MEASURING, Pace.of(0.05, 0.01)?.kind)
        assertNull(Pace.of(0.4, null))
    }
}
