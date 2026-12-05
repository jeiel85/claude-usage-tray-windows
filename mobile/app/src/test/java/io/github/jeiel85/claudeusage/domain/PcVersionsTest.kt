package io.github.jeiel85.claudeusage.domain

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class PcVersionsTest {

    @Test
    fun pcs_before_the_antigravity_account_merge_are_outdated() {
        assertEquals("1.76.1", PcVersions.RECOMMENDED_MIN)
        assertTrue(PcVersions.isOutdated("1.67.3"))
        assertTrue(PcVersions.isOutdated("1.9.0"))
        assertTrue(PcVersions.isOutdated("v1.53.0"))
        assertTrue(PcVersions.isOutdated("1.76.0"))
        assertFalse(PcVersions.isOutdated("1.76.1"))
        assertFalse(PcVersions.isOutdated("1.77.0"))
        assertFalse(PcVersions.isOutdated("1.100.0"))
        assertFalse(PcVersions.isOutdated("2.0"))
    }

    /** #363: the notice names what the update changes — a 1.70 PC's routine alerts are already quiet. */
    @Test
    fun the_reason_follows_the_oldest_change_the_pc_misses() {
        assertEquals(PcVersions.Outdated.RINGS_ROUTINE_ALERTS, PcVersions.outdated("1.67.3"))
        assertEquals(PcVersions.Outdated.SPLITS_ACCOUNT_CARDS, PcVersions.outdated("1.68.0"))
        assertEquals(PcVersions.Outdated.SPLITS_ACCOUNT_CARDS, PcVersions.outdated("1.76.0"))
        assertNull(PcVersions.outdated("1.76.1"))
        assertNull(PcVersions.outdated(null))
        assertNull(PcVersions.outdated("dev"))
    }

    @Test
    fun build_and_prerelease_tails_are_ignored() {
        assertTrue(PcVersions.isOutdated("1.76.0+abc123"))
        assertFalse(PcVersions.isOutdated("1.76.1-beta")) // the tails around RECOMMENDED_MIN (1.76.1, #363)
    }

    @Test
    fun unknown_versions_do_not_nag() {
        listOf(null, "", "  ", "dev", "1.x.0", "1.2.3.4.5", "-1.0.0").forEach {
            assertFalse("\"$it\"", PcVersions.isOutdated(it))
        }
    }
}
