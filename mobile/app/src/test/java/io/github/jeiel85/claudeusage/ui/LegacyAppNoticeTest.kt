package io.github.jeiel85.claudeusage.ui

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

/** #256: the notice that offers to remove the app from before the package rename (#254). */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35])
class LegacyAppNoticeTest {

    @Test
    fun the_manifest_lets_the_app_see_that_package() {
        // On API 30+ a package missing from <queries> looks uninstalled, so the notice would silently never show.
        val manifest = File("src/main/AndroidManifest.xml")
        assertTrue("run from the app module: ${manifest.absolutePath}", manifest.isFile)
        val doc = DocumentBuilderFactory.newInstance().apply { isNamespaceAware = true }.newDocumentBuilder().parse(manifest)
        val queries = doc.getElementsByTagName("queries")
        val visible = (0 until queries.length).flatMap { q ->
            val packages = (queries.item(q) as Element).getElementsByTagName("package")
            (0 until packages.length).map {
                (packages.item(it) as Element).getAttributeNS("http://schemas.android.com/apk/res/android", "name")
            }
        }
        assertTrue("<queries> has $visible, not $LEGACY_PACKAGE", LEGACY_PACKAGE in visible)
    }

    @Test
    fun follows_whether_the_old_app_is_installed() {
        val context = RuntimeEnvironment.getApplication()
        val packages = shadowOf(context.packageManager)
        assertFalse(isLegacyInstalled(context))
        packages.installPackage(PackageInfo().apply { packageName = LEGACY_PACKAGE })
        assertTrue(isLegacyInstalled(context))
        packages.removePackage(LEGACY_PACKAGE)
        assertFalse(isLegacyInstalled(context))
    }
}
