package io.github.jeiel85.claudeusage

import android.content.Context
import android.content.Intent
import org.junit.Assert.assertEquals
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.Robolectric
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config

/** #246: the design preview's sample alerts must not land in the phone's real notification center. */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35])
class DesignPreviewHistoryTest {

    @Test
    fun the_preview_leaves_the_real_alert_history_alone() {
        val app = RuntimeEnvironment.getApplication()
        val history = app.getSharedPreferences("cut_push_history", Context.MODE_PRIVATE)
        history.edit().putString("probe", "kept").commit() // a stand-in for what the user already has
        val before = history.all

        for (screen in listOf("history", "accounts")) {
            val intent = Intent(app, DesignPreviewActivity::class.java).putExtra("screen", screen)
            Robolectric.buildActivity(DesignPreviewActivity::class.java, intent).setup().pause().stop().destroy()
        }

        assertEquals(before, history.all)
    }
}
