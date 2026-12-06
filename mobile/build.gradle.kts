plugins {
    id("com.android.application") version "8.13.2" apply false
    id("org.jetbrains.kotlin.android") version "2.0.21" apply false
    id("org.jetbrains.kotlin.plugin.compose") version "2.0.21" apply false
    // Screen tests on the JVM (#246, docs/DECISIONS.md D-2): `-Proborazzi.test.record=true` writes their PNGs.
    id("io.github.takahirom.roborazzi") version "1.29.0" apply false
}
