package io.github.jeiel85.claudeusage.ui

import androidx.compose.ui.graphics.Color
import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.math.pow

/**
 * #246: every text colour must be readable on the surfaces it is drawn on — WCAG AA asks 4.5:1 for normal text.
 * TextDim was 2.7:1 on a card (labels, times, hints were hard to read in daylight).
 */
class PaletteContrastTest {

    private fun channel(c: Float): Double = if (c <= 0.03928f) c / 12.92 else ((c + 0.055) / 1.055).pow(2.4)

    private fun luminance(color: Color): Double =
        0.2126 * channel(color.red) + 0.7152 * channel(color.green) + 0.0722 * channel(color.blue)

    private fun contrast(a: Color, b: Color): Double {
        val (hi, lo) = listOf(luminance(a), luminance(b)).sortedDescending()
        return (hi + 0.05) / (lo + 0.05)
    }

    private fun assertReadable(name: String, text: Color, surfaceName: String, surface: Color) {
        val ratio = contrast(text, surface)
        assertTrue("$name on $surfaceName is %.2f:1, needs 4.5:1".format(ratio), ratio >= 4.5)
    }

    @Test
    fun text_colours_reach_aa_on_the_background_and_cards() {
        val texts = mapOf("Text" to Palette.Text, "TextSoft" to Palette.TextSoft, "TextDim" to Palette.TextDim)
        val surfaces = mapOf("Bg" to Palette.Bg, "Card" to Palette.Card)
        for ((name, text) in texts) for ((surfaceName, surface) in surfaces) assertReadable(name, text, surfaceName, surface)
    }

    @Test
    fun menu_text_reaches_aa_on_raised_surfaces() {
        // Drop-down menus and the update dialog sit on Raised; their secondary lines use TextSoft.
        assertReadable("Text", Palette.Text, "Raised", Palette.Raised)
        assertReadable("TextSoft", Palette.TextSoft, "Raised", Palette.Raised)
    }

    @Test
    fun the_formula_matches_known_values() {
        // Black on white is 21:1 and a colour against itself is 1:1 — guards the helper, not the palette.
        assertTrue(contrast(Color.Black, Color.White) in 20.99..21.01)
        assertTrue(contrast(Palette.Card, Palette.Card) in 0.99..1.01)
    }
}
