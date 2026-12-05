package io.github.jeiel85.claudeusage.domain

import java.math.BigDecimal
import java.math.RoundingMode
import java.text.DecimalFormat
import java.text.DecimalFormatSymbols
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

/**
 * Credit amounts on the account cards (#365), formatted by the same rules as the PC popup
 * (`ClaudeExtraUsageText.FormatMoney`, `CodexViewModel.FormatCredits`) so both screens read alike.
 */
object CreditText {

    /** Minor units → money: USD "$1,234.50", others "57.80 EUR" (PC: invariant culture, N{places}). */
    fun money(minorUnits: Long, currency: String, exponent: Int): String {
        val places = exponent.coerceIn(0, 6)
        val value = BigDecimal.valueOf(minorUnits).movePointLeft(places)
        val pattern = if (places == 0) "#,##0" else "#,##0." + "0".repeat(places)
        val number = DecimalFormat(pattern, DecimalFormatSymbols(Locale.ROOT)).format(value)
        val code = currency.trim().uppercase(Locale.ROOT)
        return when (code) {
            "USD" -> "$$number"
            "" -> number
            else -> "$number $code"
        }
    }

    /** Codex balance: whole numbers without decimals, otherwise up to two places ("12.5", "1,000"). */
    fun balance(value: Double): String {
        val rounded = BigDecimal.valueOf(value).setScale(2, RoundingMode.HALF_EVEN)
        return DecimalFormat("#,##0.##", DecimalFormatSymbols(Locale.ROOT)).format(rounded)
    }

    /** Expiry date as the PC shows it ("12-10"), in the phone's time zone. */
    fun monthDay(epochMs: Long, zone: ZoneId = ZoneId.systemDefault()): String =
        DateTimeFormatter.ofPattern("MM-dd", Locale.ROOT).format(Instant.ofEpochMilli(epochMs).atZone(zone))
}
