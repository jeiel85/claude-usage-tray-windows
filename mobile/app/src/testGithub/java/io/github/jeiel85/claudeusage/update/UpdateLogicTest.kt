package io.github.jeiel85.claudeusage.update

import android.content.pm.PackageInstaller
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import java.util.concurrent.TimeUnit

/**
 * The updater's rules that would annoy most if wrong (#228): when to check, what to offer, what to trust.
 * The manifest shape is the one release.yml writes (same keys as Homebase's update.json).
 */
class UpdateLogicTest {

    private val sha = "a".repeat(64)

    private fun json(
        versionCode: Any = 15500,
        apkUrl: String = "https://github.com/jeiel85/claude-usage-tray-windows/releases/download/v1.55.0/ClaudeUsageTray-Mobile.apk",
        sha256: String = sha,
        minSdk: Int = 26,
        notes: String = "https://github.com/jeiel85/claude-usage-tray-windows/releases/tag/v1.55.0",
    ) = """{"versionCode":$versionCode,"versionName":"1.55.0","apkUrl":"$apkUrl","apkSizeBytes":9873837,
        |"sha256":"$sha256","minSdk":$minSdk,"releaseNotesUrl":"$notes"}""".trimMargin()

    private fun manifest(versionCode: Int = 15500, minSdk: Int = 26) =
        UpdateManifestParser.parse(json(versionCode = versionCode, minSdk = minSdk), allowHttp = false)!!

    @Test
    fun parses_the_release_manifest() {
        val m = UpdateManifestParser.parse(json(), allowHttp = false)
        assertNotNull(m)
        assertEquals(15500, m!!.versionCode)
        assertEquals(9873837L, m.apkSizeBytes)
    }

    @Test
    fun anything_suspicious_is_null() {
        assertNull(UpdateManifestParser.parse("not json", allowHttp = false))
        assertNull(UpdateManifestParser.parse("{}", allowHttp = false))
        assertNull(UpdateManifestParser.parse(json(versionCode = -1), allowHttp = false))
        assertNull(UpdateManifestParser.parse(json(versionCode = "\"x\""), allowHttp = false))
        assertNull(UpdateManifestParser.parse(json(sha256 = "short"), allowHttp = false))
        // Plain http could let a man in the middle swap the APK address; only debug verification builds allow it.
        val http = json(apkUrl = "http://10.0.2.2:8000/app.apk", notes = "http://10.0.2.2:8000/notes")
        assertNull(UpdateManifestParser.parse(http, allowHttp = false))
        assertNotNull(UpdateManifestParser.parse(http, allowHttp = true))
    }

    @Test
    fun checks_once_a_day_and_survives_a_clock_that_jumped_back() {
        val day = TimeUnit.DAYS.toMillis(1)
        val now = 10 * day
        assertTrue(UpdateDecision.shouldCheckNow(0L, now))
        assertFalse(UpdateDecision.shouldCheckNow(now - day + 1, now))
        assertTrue(UpdateDecision.shouldCheckNow(now - day, now))
        assertTrue(UpdateDecision.shouldCheckNow(now + day, now)) // last check "in the future" must not block forever
    }

    @Test
    fun offers_only_a_newer_installable_unskipped_version() {
        assertTrue(UpdateDecision.shouldOffer(manifest(15500), installedVersionCode = 15400, skippedVersionCode = 0, deviceSdk = 34))
        assertFalse(UpdateDecision.shouldOffer(manifest(15400), 15400, 0, 34)) // same
        assertFalse(UpdateDecision.shouldOffer(manifest(15300), 15400, 0, 34)) // older (dev build)
        assertFalse(UpdateDecision.shouldOffer(manifest(15500), 15400, 15500, 34)) // skipped
        assertFalse(UpdateDecision.shouldOffer(manifest(15500, minSdk = 35), 15400, 0, 34)) // would fail to install
        // Integer comparison: 1.10.0 (11000) is newer than 1.9.0 (10900), unlike a string compare.
        assertTrue(UpdateDecision.shouldOffer(manifest(11000), 10900, 0, 34))
    }

    @Test
    fun notifies_once_per_version() {
        assertTrue(UpdateDecision.shouldNotify(15500, 0))
        assertFalse(UpdateDecision.shouldNotify(15500, 15500))
        assertTrue(UpdateDecision.shouldNotify(15600, 15500))
    }

    @Test
    fun auto_install_tries_each_version_once_and_only_when_on() {
        // #281: a failed download/verify/install must not be retried every 12 hours — it falls back to the notification.
        assertTrue(UpdateDecision.shouldAutoInstall(autoInstallEnabled = true, offeredVersionCode = 15500, attemptedVersionCode = 0))
        assertFalse(UpdateDecision.shouldAutoInstall(autoInstallEnabled = true, offeredVersionCode = 15500, attemptedVersionCode = 15500))
        assertTrue(UpdateDecision.shouldAutoInstall(autoInstallEnabled = true, offeredVersionCode = 15600, attemptedVersionCode = 15500))
        assertFalse(UpdateDecision.shouldAutoInstall(autoInstallEnabled = false, offeredVersionCode = 15600, attemptedVersionCode = 0))
    }

    @Test
    fun an_install_put_off_for_the_open_app_is_retried_once_the_app_leaves() {
        // #283: someone who opens the app often would otherwise wait for a 12-hour job that never finds it closed.
        assertTrue(UpdateDecision.shouldRetryDeferred(true, true, deferredVersionCode = 15500, attemptedVersionCode = 0))
        assertFalse(UpdateDecision.shouldRetryDeferred(true, true, deferredVersionCode = 0, attemptedVersionCode = 0))
        assertFalse(UpdateDecision.shouldRetryDeferred(true, true, deferredVersionCode = 15500, attemptedVersionCode = 15500))
        assertFalse(UpdateDecision.shouldRetryDeferred(updatesEnabled = false, autoInstallEnabled = true, deferredVersionCode = 15500, attemptedVersionCode = 0))
        assertFalse(UpdateDecision.shouldRetryDeferred(updatesEnabled = true, autoInstallEnabled = false, deferredVersionCode = 15500, attemptedVersionCode = 0))
    }

    @Test
    fun session_results_that_settings_remember() {
        assertEquals(UpdateDecision.AutoInstallResult.NEEDS_CONFIRM, UpdateDecision.resultOfSessionStatus(PackageInstaller.STATUS_PENDING_USER_ACTION))
        assertEquals(UpdateDecision.AutoInstallResult.FAILED, UpdateDecision.resultOfSessionStatus(PackageInstaller.STATUS_FAILURE_STORAGE))
        assertEquals(UpdateDecision.AutoInstallResult.FAILED, UpdateDecision.resultOfSessionStatus(PackageInstaller.STATUS_FAILURE_INCOMPATIBLE))
        // Success is recorded by the replaced process; ABORTED also comes for the old session we abandon ourselves.
        assertNull(UpdateDecision.resultOfSessionStatus(PackageInstaller.STATUS_SUCCESS))
        assertNull(UpdateDecision.resultOfSessionStatus(PackageInstaller.STATUS_FAILURE_ABORTED))
    }

    @Test
    fun settings_show_a_waiting_or_failed_install_only_until_that_version_is_in() {
        fun record(result: UpdateDecision.AutoInstallResult) = UpdateDecision.AutoInstallRecord(result, 15500, "1.55.0", 1L)
        val installed = record(UpdateDecision.AutoInstallResult.INSTALLED)
        val waiting = record(UpdateDecision.AutoInstallResult.NEEDS_CONFIRM)
        val failed = record(UpdateDecision.AutoInstallResult.FAILED)
        assertNull(UpdateDecision.lastAutoInstallToShow(null, 15400))
        assertEquals(installed, UpdateDecision.lastAutoInstallToShow(installed, 15500))
        assertEquals(installed, UpdateDecision.lastAutoInstallToShow(installed, 15600))
        assertEquals(waiting, UpdateDecision.lastAutoInstallToShow(waiting, 15400))
        assertEquals(failed, UpdateDecision.lastAutoInstallToShow(failed, 15400))
        // Finished from the notification or installed by hand: "waiting" / "failed" would be wrong now.
        assertNull(UpdateDecision.lastAutoInstallToShow(waiting, 15500))
        assertNull(UpdateDecision.lastAutoInstallToShow(failed, 15600))
    }

    @Test
    fun a_manual_check_says_what_it_found_while_updates_stay_on() {
        val m = manifest(15500)
        assertEquals(
            UpdateDecision.ManualCheckAction.Offer(m),
            UpdateDecision.afterManualCheck(UpdateRefresh.ManualResult.Offer(m), enabledNow = true),
        )
        assertEquals(
            UpdateDecision.ManualCheckAction.ShowLatest,
            UpdateDecision.afterManualCheck(UpdateRefresh.ManualResult.UpToDate, enabledNow = true),
        )
        assertEquals(
            UpdateDecision.ManualCheckAction.ShowFailed,
            UpdateDecision.afterManualCheck(UpdateRefresh.ManualResult.Failed, enabledNow = true),
        )
        assertEquals(
            UpdateDecision.ManualCheckAction.Nothing,
            UpdateDecision.afterManualCheck(UpdateRefresh.ManualResult.Disabled, enabledNow = true),
        )
    }

    @Test
    fun turning_updates_off_during_a_manual_check_drops_its_answer() {
        // #250: the switch went off while the request was out — a late offer must not bring the banner back.
        val late = listOf(
            UpdateRefresh.ManualResult.Offer(manifest(15500)),
            UpdateRefresh.ManualResult.UpToDate,
            UpdateRefresh.ManualResult.Failed,
            UpdateRefresh.ManualResult.Disabled,
        )
        for (result in late) {
            assertEquals(UpdateDecision.ManualCheckAction.Nothing, UpdateDecision.afterManualCheck(result, enabledNow = false))
        }
    }
}
