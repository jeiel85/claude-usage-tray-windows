package io.github.jeiel85.claudeusage.update

import android.content.pm.ApplicationInfo
import android.content.pm.PackageInfo
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.Shadows.shadowOf
import org.robolectric.annotation.Config
import org.w3c.dom.Element
import java.io.File
import javax.xml.parsers.DocumentBuilderFactory

/** #288: a phone without a working Play Store is "not from Play", not "try again later". */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35])
class StoreUpdatesTest {

    @Test
    fun the_play_store_counts_only_when_installed_and_enabled() {
        val context = RuntimeEnvironment.getApplication()
        val packages = shadowOf(context.packageManager)
        assertFalse(StoreUpdates.isPlayStoreAvailable(context))

        val store = PackageInfo().apply {
            packageName = StoreUpdates.PLAY_STORE_PACKAGE
            applicationInfo = ApplicationInfo().apply { packageName = StoreUpdates.PLAY_STORE_PACKAGE; enabled = true }
        }
        packages.installPackage(store)
        assertTrue(StoreUpdates.isPlayStoreAvailable(context))

        packages.removePackage(StoreUpdates.PLAY_STORE_PACKAGE)
        store.applicationInfo!!.enabled = false
        packages.installPackage(store)
        assertFalse(StoreUpdates.isPlayStoreAvailable(context))
    }

    @Test
    fun the_play_manifest_lets_the_app_see_the_play_store() {
        // Without it every phone on API 30+ would look like it has no Play Store, and no update would ever be offered.
        val manifest = File("src/play/AndroidManifest.xml")
        assertTrue("run from the app module: ${manifest.absolutePath}", manifest.isFile)
        val doc = DocumentBuilderFactory.newInstance().apply { isNamespaceAware = true }.newDocumentBuilder().parse(manifest)
        val queries = doc.getElementsByTagName("queries")
        val visible = (0 until queries.length).flatMap { q ->
            val packages = (queries.item(q) as Element).getElementsByTagName("package")
            (0 until packages.length).map {
                (packages.item(it) as Element).getAttributeNS("http://schemas.android.com/apk/res/android", "name")
            }
        }
        assertTrue("<queries> has $visible", StoreUpdates.PLAY_STORE_PACKAGE in visible)
    }
}
