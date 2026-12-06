package io.github.jeiel85.claudeusage.update

import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config
import java.util.concurrent.CountDownLatch
import java.util.concurrent.Executors
import java.util.concurrent.TimeUnit
import java.util.concurrent.atomic.AtomicInteger

/** #250: the home banner and the settings card ask at the same moment — one request goes out, both get the answer. */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35])
class UpdateRefreshTest {

    private val original = UpdateRefresh.fetch

    @After
    fun restore() {
        UpdateRefresh.fetch = original
    }

    private val raw = """{"versionCode":99999999,"versionName":"99.0.0",
        |"apkUrl":"https://github.com/jeiel85/claude-usage-tray-windows/releases/download/v99.0.0/ClaudeUsageTray-Mobile.apk",
        |"apkSizeBytes":1000,"sha256":"${"a".repeat(64)}","minSdk":26,
        |"releaseNotesUrl":"https://github.com/jeiel85/claude-usage-tray-windows/releases/tag/v99.0.0"}""".trimMargin()

    @Test
    fun two_screens_checking_together_send_one_request() {
        val preferences = UpdatePreferences(RuntimeEnvironment.getApplication())
        val fetches = AtomicInteger()
        UpdateRefresh.fetch = {
            fetches.incrementAndGet()
            Thread.sleep(150) // the request is still out when the second screen asks
            raw
        }
        val start = CountDownLatch(1)
        val pool = Executors.newFixedThreadPool(2)
        try {
            val results = List(2) {
                pool.submit<UpdateManifest?> {
                    start.await()
                    UpdateRefresh.run(preferences)
                }
            }
            start.countDown()
            val manifests = results.map { it.get(10, TimeUnit.SECONDS) }
            assertEquals(1, fetches.get())
            manifests.forEach { assertNotNull(it); assertEquals(99999999, it!!.versionCode) }
        } finally {
            pool.shutdownNow()
        }
    }
}
