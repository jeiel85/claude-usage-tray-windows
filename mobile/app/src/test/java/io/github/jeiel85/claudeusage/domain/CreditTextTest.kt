package io.github.jeiel85.claudeusage.domain

import org.junit.Assert.assertEquals
import org.junit.Test
import java.time.ZoneOffset

/** #365: the phone formats credit amounts like the PC popup (`ClaudeExtraUsageText.FormatMoney`, `FormatCredits`). */
class CreditTextTest {
    @Test
    fun money_follows_the_pc_rules() {
        assertEquals("$57.80", CreditText.money(5780, "USD", 2))
        assertEquals("$1,234.50", CreditText.money(123450, "usd", 2))
        assertEquals("57.80 EUR", CreditText.money(5780, "EUR", 2))
        assertEquals("1,000 JPY", CreditText.money(1000, "JPY", 0))
    }

    @Test
    fun balance_drops_needless_decimals() {
        assertEquals("12.5", CreditText.balance(12.5))
        assertEquals("1,000", CreditText.balance(1000.0))
        assertEquals("0.33", CreditText.balance(0.3333))
    }

    @Test
    fun expiry_is_month_and_day_in_the_phone_zone() {
        // 2026-12-09T20:00Z is already the 10th in Seoul.
        val ms = 1_796_846_400_000L
        assertEquals("12-09", CreditText.monthDay(ms, ZoneOffset.UTC))
        assertEquals("12-10", CreditText.monthDay(ms, ZoneOffset.ofHours(9)))
    }
}
