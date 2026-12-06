package io.github.jeiel85.claudeusage.update

import android.app.Application
import android.app.PendingIntent
import android.app.job.JobScheduler
import android.content.Intent
import android.content.pm.PackageInstaller
import io.github.jeiel85.claudeusage.BuildConfig
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.Shadows.shadowOf
import org.robolectric.annotation.Config

/** #283: what the background install leaves behind, and when it tries again. */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35])
class UpdateAutoInstallerTest {

    private val app: Application = RuntimeEnvironment.getApplication()
    private val installer get() = app.packageManager.packageInstaller

    private fun leftoverSession(): Int =
        installer.createSession(PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL))

    @Test
    fun dismissing_the_ready_notification_drops_the_waiting_session() {
        leftoverSession()
        assertEquals(1, installer.mySessions.size)
        // What the notification's delete intent delivers.
        UpdateInstallReceiver().onReceive(app, shadowIntentOf(UpdateAutoInstaller.confirmDismissedIntent(app)))
        assertTrue(installer.mySessions.isEmpty())
    }

    @Test
    fun the_new_version_starting_drops_old_sessions_and_records_the_install() {
        leftoverSession()
        val preferences = UpdatePreferences(app)
        preferences.setInstallingVersionCode(BuildConfig.VERSION_CODE)
        UpdateInstallReceiver().onReceive(app, Intent(Intent.ACTION_MY_PACKAGE_REPLACED))
        assertTrue(installer.mySessions.isEmpty())
        val last = preferences.lastAutoInstall()
        assertNotNull(last)
        assertEquals(UpdateDecision.AutoInstallResult.INSTALLED, last!!.result)
        assertEquals(BuildConfig.VERSION_CODE, last.versionCode)
        assertEquals(BuildConfig.VERSION_NAME, last.versionName)
    }

    @Test
    fun a_manual_update_also_drops_old_sessions() {
        leftoverSession()
        UpdateInstallReceiver().onReceive(app, Intent(Intent.ACTION_MY_PACKAGE_REPLACED)) // not an auto install
        assertTrue(installer.mySessions.isEmpty())
        assertNull(UpdatePreferences(app).lastAutoInstall())
    }

    @Test
    fun leaving_the_app_schedules_a_retry_only_for_a_deferred_version() {
        val scheduler = app.getSystemService(JobScheduler::class.java)
        val preferences = UpdatePreferences(app)
        UpdateCheckScheduler.scheduleDeferredRetry(app)
        assertTrue("nothing was deferred", scheduler.allPendingJobs.isEmpty())

        preferences.setAutoInstallDeferredVersionCode(99_999_999)
        UpdateCheckScheduler.scheduleDeferredRetry(app)
        val job = scheduler.allPendingJobs.single()
        assertTrue(job.minLatencyMillis > 0) // gives a quick return to the app the chance to keep its screen
        assertEquals(UpdateCheckJobService::class.java.name, job.service.className)

        // Turning updates off cancels the retry together with the periodic check.
        preferences.setEnabled(false)
        UpdateCheckScheduler.sync(app)
        assertTrue(scheduler.allPendingJobs.isEmpty())
    }

    /** The broadcast a PendingIntent would send, read back through Robolectric. */
    private fun shadowIntentOf(pending: PendingIntent): Intent = shadowOf(pending).savedIntent
}
