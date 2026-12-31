package io.github.jeiel85.claudeusage.ui

import android.content.Context
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import io.github.jeiel85.claudeusage.R

/** The tokens of `DESIGN.md` — the same values as the PC's `Views/Theme.xaml`, so the phone reads as the same product. */
object Palette {
    val Bg = Color(0xFF07080A)
    val Card = Color(0xFF0D0D0D)
    /** Hairline around cards and between rows — lifts a card off the background without a heavy fill. */
    val CardBorder = Color(0xFF242728)
    /** Raised elements inside a card (chips, the selected tab pill). */
    val Raised = Color(0xFF242728)
    val Line = Color(0xFF434345)
    val Track = Color(0xFF242728)
    val Text = Color(0xFFF4F4F6)
    val TextSoft = Color(0xFF9C9C9D)
    /**
     * Secondary details (reset times, "from PC", hints). At least 4.5:1 on [Card] and [Bg] (WCAG AA for body text,
     * #246) — the old #5A5F7A was 2.7:1 and hard to read in daylight. Still a step below [TextSoft]. `PaletteContrastTest`.
     */
    val TextDim = Color(0xFF838486)
    /** Primary actions and switches: white with [OnPrimary] on it. The frame itself carries no colour. */
    val Primary = Color(0xFFFFFFFF)
    val OnPrimary = Color(0xFF000000)
    val Ok = Color(0xFF59D499)
    val Warn = Color(0xFFFFC533)
    val Danger = Color(0xFFFF6161)

    /** The number next to a bar: plain, red once the window has nearly run out. Amber belongs to "ahead of pace" only. */
    fun usageText(usage: Double): Color = if (usage >= 0.9) Danger else Text

    /** One colour per service for its monogram and bars — the same table as the PC popup (`DESIGN.md`). */
    fun forProvider(provider: String): Color = when (provider) {
        "claude" -> Color(0xFFA78BFA)
        "codex" -> Color(0xFF59D499)
        "opencode" -> Color(0xFFFB923C)
        // DeepSeek 무료 API(100milionseek, #318) — PC 팝업과 같은 DeepSeek 파랑.
        "100milionseek" -> Color(0xFF57C1FF)
        "antigravity" -> Color(0xFF8FA8FF)
        else -> TextSoft
    }
}

@Composable
fun AppTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = darkColorScheme(
            primary = Palette.Primary,
            onPrimary = Palette.OnPrimary,
            background = Palette.Bg,
            onBackground = Palette.Text,
            surface = Palette.Bg,
            onSurface = Palette.Text,
            surfaceVariant = Palette.Card,
            onSurfaceVariant = Palette.TextSoft,
            outline = Palette.Line,
            outlineVariant = Palette.CardBorder,
            // Dialogs and menus: the card colour instead of Material's default grey-violet.
            surfaceContainer = Palette.Card,
            surfaceContainerHigh = Palette.Card,
            surfaceContainerHighest = Palette.Raised,
        ),
        content = content,
    )
}

/** Two letters per service, the same marks as the PC popup (`ServiceMark`): "C" alone was both Claude and Codex. */
fun providerMark(provider: String): String = when (provider) {
    "claude" -> "Cl"
    "codex" -> "Cx"
    "opencode" -> "Oc"
    "100milionseek" -> "Ds"
    "antigravity" -> "Ag"
    else -> provider.take(2).replaceFirstChar { it.uppercase() }
}

/** Provider names are product names — the same in every language. */
fun providerName(provider: String): String = when (provider) {
    "claude" -> "Claude"
    "codex" -> "Codex"
    "opencode" -> "OpenCode"
    // 피드의 provider 값은 중계 서비스 이름이지만 사용자가 아는 이름은 모델 쪽이다(#318).
    "100milionseek" -> "DeepSeek"
    "antigravity" -> "Antigravity"
    else -> provider.replaceFirstChar { it.uppercase() }
}

/** "2h 13m", "3d 4h", "45m" — unit letters only, so no translation is needed. */
fun compactDuration(ms: Long): String {
    val minutes = (ms / 60_000).coerceAtLeast(0)
    val days = minutes / (24 * 60)
    val hours = (minutes / 60) % 24
    val mins = minutes % 60
    return when {
        days > 0 -> if (hours > 0) "${days}d ${hours}h" else "${days}d"
        hours > 0 -> if (mins > 0) "${hours}h ${mins}m" else "${hours}h"
        else -> "${mins.coerceAtLeast(1)}m"
    }
}

/** Window length as a short label: 300 → "5h", 10080 → "7d". */
fun windowLabel(minutes: Int?): String? = when {
    minutes == null || minutes <= 0 -> null
    minutes % (24 * 60) == 0 -> "${minutes / (24 * 60)}d"
    minutes % 60 == 0 -> "${minutes / 60}h"
    else -> "${minutes}m"
}

/** "just now", "5 min ago", … (localized). */
fun ago(context: Context, thenMs: Long, nowMs: Long): String {
    val minutes = ((nowMs - thenMs) / 60_000).coerceAtLeast(0).toInt()
    return when {
        minutes < 1 -> context.getString(R.string.just_now)
        minutes < 60 -> context.getString(R.string.minutes_ago, minutes)
        minutes < 48 * 60 -> context.getString(R.string.hours_ago, minutes / 60)
        else -> context.getString(R.string.days_ago, minutes / (24 * 60))
    }
}

/** 2_734_000 → "2.7M". */
fun compactNumber(n: Long): String = when {
    n >= 1_000_000_000 -> String.format(java.util.Locale.US, "%.1fB", n / 1e9)
    n >= 1_000_000 -> String.format(java.util.Locale.US, "%.1fM", n / 1e6)
    n >= 1_000 -> String.format(java.util.Locale.US, "%.1fK", n / 1e3)
    else -> n.toString()
}
