package io.github.jeiel85.claudeusage.ui

import android.content.res.Configuration
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.semantics.SemanticsActions
import androidx.compose.ui.semantics.SemanticsProperties
import androidx.compose.ui.semantics.getOrNull
import androidx.compose.ui.test.SemanticsMatcher
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onAllNodesWithText
import androidx.compose.ui.test.onRoot
import androidx.compose.ui.text.TextLayoutResult
import androidx.compose.ui.unit.Density
import androidx.compose.ui.unit.dp
import com.github.takahirom.roborazzi.captureRoboImage
import io.github.jeiel85.claudeusage.domain.AccountAggregator
import io.github.jeiel85.claudeusage.domain.AccountCard
import io.github.jeiel85.claudeusage.domain.PcConnection
import io.github.jeiel85.claudeusage.domain.PcStatus
import io.github.jeiel85.claudeusage.domain.SampleData
import io.github.jeiel85.claudeusage.net.CodexCredits
import io.github.jeiel85.claudeusage.net.ConsoleCredits
import io.github.jeiel85.claudeusage.push.HistoryEntry
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.ParameterizedRobolectricTestRunner
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode
import java.time.LocalDate
import java.time.ZoneId
import java.util.Locale

/**
 * Screen checks on the JVM (#246, docs/DECISIONS.md D-2): the account cards, the credit rows (#367), the PC list, the
 * display settings and the notification rows (#409) in every app language, at the default and the largest font size, on a 360 dp wide phone.
 *
 * What fails a case: a text cut off or ended with "…", or a line broken inside a Latin word or a number (a sign that a
 * row squeezed its label to a sliver). Also the accessibility rules of #246/#272: the service mark is not read out,
 * every usage bar says its value. With `-Proborazzi.test.record=true` each case also writes a PNG to
 * `app/build/outputs/roborazzi/` to look at; the PNGs are not compared against stored ones (D-2).
 */
@RunWith(ParameterizedRobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [35], qualifiers = "w360dp-h4000dp-hdpi")
class ScreenLayoutTest(private val screen: String, private val language: String, private val fontScale: Float) {

    companion object {
        @JvmStatic
        @ParameterizedRobolectricTestRunner.Parameters(name = "{0}-{1}-x{2}")
        fun cases(): List<Array<Any>> =
            listOf("accounts", "credits", "pcs", "settings", "history").flatMap { screen ->
                listOf("en", "ko", "ja", "zh").flatMap { language -> listOf(1.0f, 2.0f).map { arrayOf<Any>(screen, language, it) } }
            }
    }

    @get:Rule val compose = createComposeRule()

    private val now = System.currentTimeMillis()

    private val defaultLocale = Locale.getDefault()

    /** DateUtils writes dates in the process's default language, not the composition's, so the rows' times need it set. */
    @Before
    fun useLanguageForDates() {
        if (screen == "history") Locale.setDefault(Locale.forLanguageTag(language))
    }

    @After
    fun restoreLocale() = Locale.setDefault(defaultLocale)

    private val sampleCards: List<AccountCard> by lazy {
        AccountAggregator.aggregate(SampleData.status(now).values.map { it.toView() }, now)
    }

    /** Long amounts and other currencies on the credit rows (#367): KRW and JPY have no minor unit, EUR wraps the code. */
    private fun creditCards(): List<AccountCard> {
        val claude = sampleCards.first { it.provider == "claude" }
        val codex = sampleCards.first { it.provider == "codex" }
        fun console(remaining: Long, granted: Long, exponent: Int, currency: String) =
            claude.copy(consoleCredits = ConsoleCredits(remaining, granted, exponent, currency, now + 20 * DAY, now - 10 * DAY))
        return listOf(
            console(1_234_567, 2_000_000, 0, "KRW"),
            console(12_345_678, 20_000_000, 0, "JPY"),
            console(123_456_789, 200_000_000, 2, "EUR"),
            console(1_234_567, 2_000_000, 2, "USD"),
            codex.copy(codexCredits = CodexCredits(1_234_567.89, unlimited = false)),
        )
    }

    /** A PC paired only through the removed Cloudflare Tunnel (#381): no path left, so it can only keep retrying. */
    private fun pcWithoutPath(): PcStatus {
        val sample = SampleData.status(now).values.first()
        return sample.copy(
            pc = sample.pc.copy(endpoints = emptyList()), connection = PcConnection.RETRYING, endpointLabel = null,
            detail = "no endpoints", retryInSeconds = 30, snapshot = null, receivedAtMs = null,
        )
    }

    /** Alerts from today and from last year (#409): each January the list still holds December's. */
    private fun alerts(): List<HistoryEntry> {
        val lastYear = LocalDate.now().withDayOfYear(1).minusDays(1).atTime(22, 10).atZone(ZoneId.systemDefault()).toInstant().toEpochMilli()
        fun alert(id: String, category: String, atMs: Long, account: String? = null) =
            HistoryEntry(id, "DESKTOP-STUDIO", category, "info", "Claude 90%", null, null, atMs, atMs, account)
        return listOf(
            alert("today", "usage", now),
            alert("last-year-usage", "usage", lastYear),
            alert("last-year-rate-limit", "rate_limit", lastYear),
            alert("last-year-account", "exhaustion", lastYear, account = "Kim Minjun · Acme Corp"),
        )
    }

    @Composable
    private fun Localized(content: @Composable () -> Unit) {
        val base = LocalContext.current
        val configuration = Configuration(base.resources.configuration).apply {
            setLocale(Locale.forLanguageTag(language))
            fontScale = this@ScreenLayoutTest.fontScale
        }
        val density = LocalDensity.current.density
        CompositionLocalProvider(
            LocalContext provides base.createConfigurationContext(configuration),
            LocalConfiguration provides configuration,
            LocalDensity provides Density(density, fontScale),
            content = content,
        )
    }

    @Test
    fun fits_and_reads_well() {
        compose.setContent {
            Localized {
                AppTheme {
                    Column(
                        Modifier.width(360.dp).verticalScroll(rememberScrollState()).background(Palette.Bg).padding(16.dp),
                        verticalArrangement = Arrangement.spacedBy(12.dp),
                    ) {
                        when (screen) {
                            "accounts" -> sampleCards.forEach { AccountCardView(it, now) }
                            "credits" -> creditCards().forEach { AccountCardView(it, now) }
                            "pcs" -> (SampleData.status(now).values + pcWithoutPath()).forEach {
                                PcRow(it, now, onRemove = {}, onRename = { _, _ -> })
                            }
                            "settings" -> DisplaySettings()
                            "history" -> alerts().forEach { HistoryRow(it, unread = true) }
                        }
                    }
                }
            }
        }
        compose.waitForIdle()
        compose.onRoot().captureRoboImage("build/outputs/roborazzi/$screen-$language-x$fontScale.png")

        val texts = compose.onAllNodes(SemanticsMatcher.keyIsDefined(SemanticsActions.GetTextLayoutResult), useUnmergedTree = true)
            .fetchSemanticsNodes()
        assertTrue("no text found", texts.isNotEmpty())
        for (node in texts) {
            val layouts = mutableListOf<TextLayoutResult>()
            node.config[SemanticsActions.GetTextLayoutResult].action?.invoke(layouts)
            layouts.forEach(::assertFits)
        }

        if (screen == "pcs") {
            // #381: only the PC without a path says that it has none.
            compose.onAllNodesWithText("Cloudflare Tunnel", substring = true).fetchSemanticsNodes().let { assertEquals(1, it.size) }
        }
        if (screen == "history") {
            // #409: a 30-day list needs no year, and writing one pushed the PC's name off the row.
            val lastYear = (LocalDate.now().year - 1).toString()
            assertEquals(0, compose.onAllNodesWithText(lastYear, substring = true, useUnmergedTree = true).fetchSemanticsNodes().size)
        }
        if (screen == "accounts" || screen == "credits") {
            // #246: the monogram is decoration — the card already says the provider's name.
            // The merged tree is what TalkBack walks; the unmerged one still holds the cleared Text node.
            listOf("Cl", "Cx", "Ag").forEach { mark -> assertEquals(0, compose.onAllNodesWithText(mark).fetchSemanticsNodes().size) }
            // #272: every usage bar is a progress bar with its value in words.
            val bars = compose.onAllNodes(SemanticsMatcher.keyIsDefined(SemanticsProperties.ProgressBarRangeInfo), useUnmergedTree = true)
                .fetchSemanticsNodes()
            assertTrue("no usage bars", bars.isNotEmpty())
            bars.forEach { assertFalse(it.config.getOrNull(SemanticsProperties.StateDescription).isNullOrBlank()) }
        }
    }

    private fun assertFits(layout: TextLayoutResult) {
        val text = layout.layoutInput.text.text
        val where = "\"$text\" ($screen, $language, x$fontScale)"
        // The semantics action lays the paragraph out again at the full max width, so its own hasVisualOverflow is not the
        // drawn text's: didOverflowWidth is always true for a text narrower than its constraints, and the height can differ
        // where CJK lines break elsewhere. So: lines past maxLines; a text its parent held to a height it needed more of
        // (a fixed-size box); each line's ink wider than the text.
        val input = layout.layoutInput
        if (input.maxLines != Int.MAX_VALUE) assertFalse("more lines than it may show: $where", layout.multiParagraph.didExceedMaxLines)
        if (input.constraints.hasBoundedHeight && layout.size.height >= input.constraints.maxHeight) {
            assertFalse(
                "cut off at the bottom: $where (${layout.multiParagraph.height} > ${layout.size.height})",
                layout.multiParagraph.height > layout.size.height + 0.5f,
            )
        }
        for (line in 0 until layout.lineCount) {
            val width = layout.getLineRight(line) - layout.getLineLeft(line)
            assertFalse("cut off at the side: $where ($width > ${layout.size.width})", width > layout.size.width + 0.5f)
            assertFalse("ends with an ellipsis: $where", layout.isLineEllipsized(line))
            if (line == layout.lineCount - 1) continue
            val end = layout.getLineEnd(line)
            if (end in 1 until text.length) {
                assertFalse("line broken inside \"${text.substring(maxOf(0, end - 6), minOf(text.length, end + 6))}\": $where", joins(text[end - 1], text[end]))
            }
        }
    }

    /** Two characters of one Latin word or number ("Cred|its", "1,2|34") — a break between them is a squeezed column. */
    private fun joins(before: Char, after: Char): Boolean {
        fun latin(c: Char) = c.code < 0x250 && c.isLetterOrDigit()
        return (latin(before) || before == ',' || before == '.' || before == '$') && latin(after)
    }

    private val DAY = 24 * 60 * 60 * 1000L
}
