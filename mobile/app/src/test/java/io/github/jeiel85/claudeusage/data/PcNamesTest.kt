package io.github.jeiel85.claudeusage.data

import io.github.jeiel85.claudeusage.net.Endpoint
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

/** PC names (#271): the PC's own name and this phone's alias are cleaned the same way the PC cleans its setting. */
class PcNamesTest {

    @Test
    fun blankNamesAreNull() {
        assertNull(PcNames.clean(null))
        assertNull(PcNames.clean(""))
        assertNull(PcNames.clean(" \n\t "))
    }

    @Test
    fun foldsWhitespaceAndControlCharactersIntoOneLine() {
        assertEquals("Home PC", PcNames.clean("  Home\r\n\tPC  "))
        assertEquals("a b", PcNames.clean("a\u0007b"))
        assertEquals("거실 데스크톱", PcNames.clean("거실   데스크톱"))
    }

    @Test
    fun cutsAtTheLimitWithoutSplittingAnEmoji() {
        assertEquals("x".repeat(PcNames.MAX_ALIAS), PcNames.clean("x".repeat(50), PcNames.MAX_ALIAS))
        val name = "x".repeat(31) + "💻"
        assertEquals("x".repeat(31), PcNames.clean(name, PcNames.MAX_ALIAS))
        assertEquals(name, PcNames.clean(name, 33))
    }

    /** #274: snapshots and pushes in the order they arrive, each stamped with the PC's send time. */
    private fun applyAll(start: PcNames.Stamped, vararg messages: Pair<String, Long>): PcNames.Stamped =
        messages.fold(start) { stored, (name, at) -> PcNames.next(stored, name, at) ?: stored }

    @Test
    fun aLatePushDoesNotBringBackTheOldName() {
        val start = PcNames.Stamped("DESKTOP-1", 0L)
        // Renamed at 2000; a push sent at 1500 (old name) is delivered after the snapshot with the new one.
        assertEquals("Study", applyAll(start, "Study" to 2_000L, "DESKTOP-1" to 1_500L).name)
        // In order, the rename still applies.
        assertEquals("Study", applyAll(start, "DESKTOP-1" to 1_500L, "Study" to 2_000L).name)
    }

    @Test
    fun anUnchangedNameMovesItsTimeSoAnInBetweenRenameCannotWin() {
        // A → B (missed) → A again: the late B from between must lose to the newer A.
        val start = PcNames.Stamped("A", 1_000L)
        val confirmed = applyAll(start, "A" to 3_000L)
        assertEquals(PcNames.Stamped("A", 3_000L), confirmed)
        assertEquals("A", applyAll(confirmed, "B" to 2_000L).name)
        // Nothing to store for the same message twice.
        assertNull(PcNames.next(confirmed, "A", 3_000L))
    }

    @Test
    fun messagesWithoutATimeApplyButLeaveTheStampAlone() {
        val start = PcNames.Stamped("A", 3_000L)
        assertEquals(PcNames.Stamped("B", 3_000L), PcNames.next(start, "B", 0L))
        assertNull(PcNames.next(start, "A", 0L))
    }

    @Test
    fun aliasWinsOverThePcsNameUntilCleared() {
        val pc = PcEntry("pc", "DESKTOP-1", listOf(Endpoint(Endpoint.LAN, "192.168.0.10", 47830, true)), "dev", "token")
        assertEquals("DESKTOP-1", pc.displayName)
        assertEquals("Study", pc.copy(alias = "Study").displayName)
        assertEquals("Renamed", pc.copy(name = "Renamed").displayName)
    }
}
