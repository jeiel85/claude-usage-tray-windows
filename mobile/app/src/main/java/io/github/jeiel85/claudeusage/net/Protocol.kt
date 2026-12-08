package io.github.jeiel85.claudeusage.net

import org.json.JSONArray
import org.json.JSONObject
import java.time.Duration
import java.time.OffsetDateTime
import java.time.format.DateTimeParseException

/**
 * Wire models mirroring the PC's `Services/Mobile/MobileProtocol.cs` (docs/MOBILE_PROTOCOL.md).
 * Parsing uses the platform's org.json — no serialization library in the APK. Parsers return
 * null (or throw [ProtocolException]) instead of half-filled objects.
 */
const val SCHEMA = 1

class ProtocolException(message: String) : Exception(message)

/**
 * Pairing QR content. `cu` marks it as this app's code (a Homebase QR carries `hb` instead): `1` is the
 * full form, `2` the compact form (#253, docs/DECISIONS.md D-3) that a later PC will show for a smaller QR.
 */
data class PairingOffer(
    val pcId: String,
    val pcName: String,
    val endpoints: List<Endpoint>,
    val code: String,
) {
    companion object {
        /** QR text (pairing link or raw JSON) → offer, or null when it isn't this app's code. */
        fun parse(text: String): PairingOffer? = try {
            val o = JSONObject(PairingLink.decode(text) ?: text.trim())
            when (o.optInt("cu")) {
                1 -> PairingOffer(
                    pcId = o.getString("pcId"),
                    pcName = o.getString("pcName"),
                    endpoints = Endpoint.parseList(o.optJSONArray("endpoints")),
                    code = o.getString("code"),
                )
                2 -> PairingOffer(
                    pcId = o.getString("i"),
                    pcName = o.getString("n"),
                    endpoints = compactEndpoints(o),
                    code = o.getString("c"),
                )
                else -> null
            }?.takeIf { it.endpoints.isNotEmpty() && it.code.isNotBlank() && it.pcId.isNotBlank() }
        } catch (_: Exception) {
            null
        }

        /**
         * Compact rows `[transport letter, host, port?]` → the same endpoints as the full form. The transport fixes
         * TLS and the default port; every LAN row shares the one certificate pin `h` (base64url of the SHA-256).
         * Each row still goes through [Endpoint.parse], so the security invariants are the same as for `cu: 1`.
         * Rows with an unknown letter are skipped (a later PC may add transports).
         */
        private fun compactEndpoints(o: JSONObject): List<Endpoint> {
            val pin = o.optString("h").ifBlank { null }?.let(::pinHex)
            return o.optJSONArray("e").arrays().mapNotNull { row ->
                val (transport, defaultPort, tls) = COMPACT_TRANSPORTS[row.optString(0)] ?: return@mapNotNull null
                val port = if (row.length() > 2) (row.opt(2) as? Number)?.toInt() ?: return@mapNotNull null else defaultPort
                Endpoint.parse(
                    JSONObject()
                        .put("transport", transport)
                        .put("host", row.optString(1))
                        .put("port", port)
                        .put("tls", tls)
                        .apply { if (transport == Endpoint.LAN && pin != null) put("certSha256", pin) },
                )
            }
        }

        private fun pinHex(b64url: String): String? = try {
            java.util.Base64.getUrlDecoder().decode(b64url.trimEnd('='))
                .takeIf { it.size == 32 }
                ?.joinToString("") { (it.toInt() and 0xFF).toString(16).padStart(2, '0') }
        } catch (_: IllegalArgumentException) {
            null
        }

        private fun JSONArray?.arrays(): List<JSONArray> =
            if (this == null) emptyList() else (0 until length()).mapNotNull { optJSONArray(it) }

        private val COMPACT_TRANSPORTS = mapOf(
            "l" to Triple(Endpoint.LAN, DEFAULT_PORT, true),
            "t" to Triple(Endpoint.TAILSCALE, DEFAULT_PORT, false),
            // "c" was Cloudflare Tunnel (#379 removed it) — left out so old offers skip that row; never reuse it.
            "o" to Triple(Endpoint.LOOPBACK, DEFAULT_PORT, false),
        )
        private const val DEFAULT_PORT = 47830
    }
}

data class PairResponse(val deviceId: String, val token: String, val pcId: String, val pcName: String) {
    companion object {
        fun parse(json: String): PairResponse {
            val o = JSONObject(json)
            requireSchema(o)
            return PairResponse(o.getString("deviceId"), o.getString("token"), o.getString("pcId"), o.getString("pcName"))
        }
    }
}

/** `GET /api/v1/endpoints` → the PC's current paths. */
fun parseEndpointsResponse(json: String): List<Endpoint> {
    val o = JSONObject(json)
    requireSchema(o)
    return Endpoint.parseList(o.optJSONArray("endpoints"))
}

/** Which window a gauge row is: the provider's short / long window, or a named extra limit. */
enum class GaugeKind { SHORT, LONG, EXTRA, NAMED }

/**
 * One usage bar. [usage] is a fraction 0..1 (the PC sends fractions). [name] is the server's own
 * name for NAMED rows (model limits, Antigravity groups, OpenCode windows) and empty otherwise —
 * the UI labels SHORT/LONG by [windowMinutes] ("5h", "7d") so no provider wording is translated here.
 */
data class Gauge(
    val kind: GaugeKind,
    val name: String,
    val usage: Double,
    val resetAtMs: Long?,
    val windowMinutes: Int?,
    val group: String = "",
    val groupDescription: String = "",
    val bucketId: String = "",
) {
    /**
     * The value to show at [nowMs]. A window whose reset time has passed has been refilled on the
     * provider's side even if no PC observed it yet — show 0 instead of yesterday's number.
     */
    fun effective(nowMs: Long): Gauge =
        if (resetAtMs != null && resetAtMs <= nowMs) copy(usage = 0.0, resetAtMs = null) else this

    /**
     * How far [nowMs] is into this window, 0..1 — where the tray draws its time-line marker
     * (`UsageCalculator.TimeProgress`). Null when the window length is unknown or now falls outside the
     * window: a marker at the wrong place reads as a wrong pace, so none is drawn rather than a guessed one.
     */
    fun timeProgress(nowMs: Long): Double? {
        val reset = resetAtMs ?: return null
        val minutes = windowMinutes?.takeIf { it > 0 } ?: return null
        val elapsed = 1.0 - (reset - nowMs) / (minutes * 60_000.0)
        return elapsed.takeIf { it in 0.0..1.0 }
    }
}

/**
 * Claude Console promotional credits (#365) — the PC's `UsageSyncConsoleCredits`. Amounts are in the currency's
 * minor units ([exponent] 2: 5780 = 57.80). Only a PC connected to Console sends them.
 */
data class ConsoleCredits(
    val remainingMinor: Long,
    val grantedMinor: Long,
    val exponent: Int,
    val currency: String,
    val expiresAtMs: Long?,
    val grantedAtMs: Long?,
) {
    /** Bar value 0..1 — the share already used, like the PC's `ClaudeConsoleCredits.UsedFraction`. */
    val usedFraction: Double
        get() = if (grantedMinor > 0) ((grantedMinor - remainingMinor).toDouble() / grantedMinor).coerceIn(0.0, 1.0) else 0.0

    /** Time-line 0..1 from the grant to expiry (PC `TimeProgress`); null when either is unknown or now is outside. */
    fun timeProgress(nowMs: Long): Double? {
        val granted = grantedAtMs ?: return null
        val expires = expiresAtMs ?: return null
        if (expires <= granted) return null
        val elapsed = (nowMs - granted).toDouble() / (expires - granted)
        return elapsed.takeIf { it in 0.0..1.0 }
    }

    companion object {
        internal fun parse(o: JSONObject?): ConsoleCredits? {
            if (o == null) return null
            val remaining = optLong(o, "remainingMinor") ?: return null
            val granted = optLong(o, "grantedMinor") ?: return null
            return ConsoleCredits(
                remainingMinor = remaining,
                grantedMinor = granted,
                exponent = (optInt(o, "exponent") ?: 2).coerceIn(0, 6),
                currency = o.optString("currency"),
                expiresAtMs = time(o, "expiresAt"),
                grantedAtMs = time(o, "grantedAt"),
            )
        }
    }
}

/** Codex credit balance (#365) — the PC's `UsageSyncCodexCredits`. */
data class CodexCredits(val balance: Double, val unlimited: Boolean) {
    companion object {
        internal fun parse(o: JSONObject?): CodexCredits? {
            if (o == null) return null
            val balance = o.optDouble("balance", Double.NaN)
            val unlimited = o.optBoolean("unlimited")
            if (balance.isNaN() && !unlimited) return null
            return CodexCredits(if (balance.isNaN()) 0.0 else balance, unlimited)
        }
    }
}

/** Account-level quota (same meaning as the PC's `UsageSyncQuotaSnapshot`). */
data class Quota(
    val hasData: Boolean,
    val observedAtMs: Long?,
    val planType: String,
    val gauges: List<Gauge>,
    val extraCreditsLabel: String,
    val aiCredits: Long? = null,
    val aiCreditsMinimum: Long? = null,
    val consoleCredits: ConsoleCredits? = null,
    val codexCredits: CodexCredits? = null,
    /**
     * When the sending PC read [consoleCredits]/[codexCredits]. A PC whose quota read failed keeps its previous quota
     * (and that quota's [observedAtMs]) but sends credits it just read, so credits are compared by this time.
     * Null from PCs before it was added: use [observedAtMs].
     */
    val creditsObservedAtMs: Long? = null,
) {
    companion object {
        private const val SHORT_MINUTES = 300
        private const val WEEK_MINUTES = 7 * 24 * 60
        private const val CLAUDE_SHORT_MINUTES = SHORT_MINUTES
        private const val CLAUDE_LONG_MINUTES = WEEK_MINUTES
        private const val GROUP_MODELS_PREFIX = "Models within this group:"

        /**
         * Antigravity names its window ("weekly", "5h") instead of giving its length. Current PCs send the length they
         * use (`windowMinutes`, #272); this is the fallback for older PCs. Snapshots from PCs that
         * didn't send the name still carry it as the bucket id's tail ("gemini-weekly") — the PC's
         * `AntigravityViewModel.ResolveWindowLength` reads it the same way. Anything else: unknown, no marker.
         */
        internal fun antigravityWindowMinutes(window: String?, modelId: String): Int? {
            val kind = window ?: modelId.substringAfterLast('-', "")
            return when (kind.lowercase()) {
                "weekly" -> WEEK_MINUTES
                "5h" -> SHORT_MINUTES
                else -> null
            }
        }

        private fun fallbackGroupName(modelId: String): String {
            val dash = modelId.lastIndexOf('-')
            val key = if (dash > 0) modelId.substring(0, dash) else modelId
            return when (key.lowercase()) {
                "gemini" -> "Gemini Models"
                "3p" -> "Claude and GPT models"
                else -> ""
            }
        }

        private fun extractGroupModels(description: String): String {
            val trimmed = description.trim()
            return if (trimmed.startsWith(GROUP_MODELS_PREFIX, ignoreCase = true)) {
                trimmed.substring(GROUP_MODELS_PREFIX.length).trim()
            } else {
                trimmed
            }
        }

        private fun shortWindowTag(windowMinutes: Int?, rawWindow: String?): String? = when (windowMinutes) {
            SHORT_MINUTES -> "5h"
            WEEK_MINUTES -> "7d"
            else -> rawWindow
        }

        /**
         * OpenCode's monthly window runs from one calendar month before its reset to the reset, so its length
         * is 28–31 days — the PC's `OpenCodeViewModel.CalculateTimeProgress` (`ResetAt.AddMonths(-1)`).
         * Uses the reset's own offset, as the PC does.
         */
        private fun monthMinutesBefore(o: JSONObject, key: String): Int? {
            if (o.isNull(key)) return null
            return try {
                val reset = OffsetDateTime.parse(o.optString(key))
                Duration.between(reset.minusMonths(1), reset).toMinutes().toInt()
            } catch (_: DateTimeParseException) {
                null
            }
        }

        fun parse(o: JSONObject?, provider: String): Quota? {
            if (o == null) return null
            val gauges = mutableListOf<Gauge>()
            val shortReset = time(o, "shortResetAt")
            val longReset = time(o, "longResetAt")
            val shortMinutes = optInt(o, "shortWindowMinutes") ?: if (provider == "claude") CLAUDE_SHORT_MINUTES else null
            val longMinutes = optInt(o, "longWindowMinutes") ?: if (provider == "claude") CLAUDE_LONG_MINUTES else null
            // Claude always has a 5-hour window when it has data; other providers name theirs by reset time.
            val hasShort = shortReset != null || (provider == "claude" && o.optBoolean("hasData"))
            val hasLong = o.optBoolean("hasLongWindow") || longReset != null

            val models = o.optJSONArray("models").objects()
            val openCode = o.optJSONObject("openCode")
            when {
                openCode != null -> {
                    for (key in listOf("rolling", "weekly", "monthly")) {
                        val w = openCode.optJSONObject(key) ?: continue
                        // The PC sends each window's length (#272); PCs before that didn't, so infer it the PC's way.
                        val minutes = optInt(w, "windowMinutes") ?: when (key) {
                            "rolling" -> SHORT_MINUTES
                            "weekly" -> WEEK_MINUTES
                            else -> monthMinutesBefore(w, "resetAt")
                        }
                        gauges += Gauge(GaugeKind.NAMED, key, fraction(w, "usagePercent"), time(w, "resetAt"), minutes)
                    }
                }
                models.isNotEmpty() -> {
                    for (m in models) {
                        val modelId = m.optString("modelId")
                        val rawDisplayName = m.optString("displayName")
                        val rawGroupName = m.optString("groupName")
                        val rawName = listOf(rawDisplayName, rawGroupName, modelId)
                            .firstOrNull { it.isNotBlank() } ?: continue
                        val window = m.optString("window").takeIf { it.isNotBlank() }
                        val windowMinutes = optInt(m, "windowMinutes") ?: antigravityWindowMinutes(window, modelId)
                        val group = rawGroupName
                            .ifBlank { rawDisplayName.substringBefore(" · ", "").takeIf { " · " in rawDisplayName }.orEmpty() }
                            .ifBlank { fallbackGroupName(modelId) }
                        val groupDescription = extractGroupModels(m.optString("groupDescription"))
                        val shortWin = shortWindowTag(windowMinutes, window)
                        val label = if (group.isNotBlank() && shortWin != null) {
                            "$group · $shortWin"
                        } else if (window != null && !rawName.endsWith(window, ignoreCase = true)) {
                            "$rawName · $window"
                        } else {
                            rawName
                        }
                        gauges += Gauge(
                            kind = GaugeKind.NAMED,
                            name = label,
                            usage = 1.0 - fraction(m, "remainingFraction"),
                            resetAtMs = time(m, "resetAt"),
                            windowMinutes = windowMinutes,
                            group = group,
                            groupDescription = groupDescription,
                            bucketId = modelId,
                        )
                    }
                }
                else -> {
                    if (hasShort) gauges += Gauge(GaugeKind.SHORT, "", fraction(o, "shortUsagePercent"), shortReset, shortMinutes)
                    if (hasLong) gauges += Gauge(GaugeKind.LONG, "", fraction(o, "longUsagePercent"), longReset, longMinutes)
                }
            }
            for (a in o.optJSONArray("additionalQuotas").objects()) {
                val name = a.optString("limitName").ifBlank { a.optString("limitId") }
                if (name.isBlank()) continue
                gauges += Gauge(GaugeKind.NAMED, name, fraction(a, "usagePercent"), time(a, "resetAt"), optInt(a, "windowMinutes"))
            }
            if (o.optBoolean("extraHasLimit") && !o.isNull("extraUsagePercent")) {
                gauges += Gauge(GaugeKind.EXTRA, "", fraction(o, "extraUsagePercent"), null, null)
            }
            val planType = o.optString("planType")
                .ifBlank { o.optString("paidTierName") }
                .ifBlank { o.optString("tierName") }
            return Quota(
                hasData = o.optBoolean("hasData"),
                observedAtMs = time(o, "observedAtUtc"),
                planType = planType,
                gauges = gauges,
                extraCreditsLabel = o.optString("extraCreditsLabel"),
                aiCredits = optLong(o, "aiCredits"),
                aiCreditsMinimum = optLong(o, "aiCreditsMinimum"),
                consoleCredits = ConsoleCredits.parse(o.optJSONObject("consoleCredits")),
                codexCredits = CodexCredits.parse(o.optJSONObject("codexCredits")),
                creditsObservedAtMs = time(o, "creditsObservedAtUtc"),
            )
        }
    }
}

/**
 * Tokens used today on one PC (device-level; summed across PCs on an account card). [date] is the PC's
 * local date (yyyy-MM-dd): a PC that was off overnight still has yesterday's totals cached, and they
 * must not be added to today's (Codex review P2).
 */
data class TodayTotals(
    val date: String,
    val inputTokens: Long,
    val outputTokens: Long,
    val cacheReadTokens: Long,
    val cacheWriteTokens: Long,
    val sessionCount: Int,
    val requestCount: Int,
) {
    val totalTokens: Long get() = inputTokens + outputTokens + cacheReadTokens + cacheWriteTokens

    operator fun plus(o: TodayTotals) = TodayTotals(
        maxOf(date, o.date),
        inputTokens + o.inputTokens, outputTokens + o.outputTokens, cacheReadTokens + o.cacheReadTokens,
        cacheWriteTokens + o.cacheWriteTokens, sessionCount + o.sessionCount, requestCount + o.requestCount,
    )

    companion object {
        fun parse(o: JSONObject?): TodayTotals? = o?.let {
            TodayTotals(
                it.optString("date"),
                it.optLong("inputTokens"), it.optLong("outputTokens"), it.optLong("cacheReadTokens"),
                it.optLong("cacheWriteTokens"), it.optInt("sessionCount"), it.optInt("requestCount"),
            )
        }
    }
}

/** One provider's usage on one PC. [accountScope] "device" means the PC couldn't identify the account. */
data class ProviderUsage(
    val provider: String,
    val accountHash: String,
    val accountScope: String,
    val accountLabel: String,
    val observedAtMs: Long,
    val errorKind: String,
    val quota: Quota?,
    val today: TodayTotals?,
) {
    val isAccountScoped: Boolean get() = accountScope == SCOPE_ACCOUNT

    companion object {
        const val SCOPE_ACCOUNT = "account"
        const val SCOPE_DEVICE = "device"

        /** [errorKind]: the service rejected this PC's key or sign-in (#320) — only re-entering it on that PC helps. */
        const val ERROR_AUTH_FAILED = "auth_failed"

        fun parse(o: JSONObject): ProviderUsage? {
            val provider = o.optString("provider").lowercase()
            val hash = o.optString("accountHash")
            if (provider.isBlank() || !hash.matches(HASH)) return null
            return ProviderUsage(
                provider = provider,
                accountHash = hash,
                accountScope = if (o.optString("accountScope") == SCOPE_ACCOUNT) SCOPE_ACCOUNT else SCOPE_DEVICE,
                accountLabel = o.optString("accountLabel"),
                observedAtMs = time(o, "observedAt") ?: 0L,
                errorKind = o.optString("errorKind"),
                quota = Quota.parse(o.optJSONObject("quota"), provider),
                today = TodayTotals.parse(o.optJSONObject("today")),
            )
        }

        private val HASH = Regex("^[0-9a-f]{64}$")
    }
}

/** `GET /api/v1/usage` and every `WS /api/v1/live` frame. */
data class UsageSnapshot(
    val pcId: String,
    val pcName: String,
    val appVersion: String,
    val tsMs: Long,
    val providers: List<ProviderUsage>,
) {
    companion object {
        fun parse(json: String): UsageSnapshot {
            val o = JSONObject(json)
            requireSchema(o)
            return UsageSnapshot(
                pcId = o.getString("pcId"),
                pcName = o.optString("pcName"),
                appVersion = o.optString("appVersion"),
                tsMs = time(o, "ts") ?: 0L,
                providers = o.optJSONArray("providers").objects().mapNotNull(ProviderUsage::parse),
            )
        }
    }
}

/** The PC's error body (`{schema, error, message}`), for showing why pairing failed. */
fun errorCode(json: String?): String? = try {
    json?.let { JSONObject(it).optString("error").ifBlank { null } }
} catch (_: Exception) {
    null
}

private fun requireSchema(o: JSONObject) {
    val schema = o.optInt("schema")
    if (schema != SCHEMA) throw ProtocolException("Unsupported schema $schema")
}

/** ISO 8601 with offset (what .NET writes for DateTimeOffset) → epoch ms, or null. */
internal fun time(o: JSONObject, key: String): Long? {
    if (o.isNull(key)) return null
    val text = o.optString(key).ifBlank { return null }
    return try {
        OffsetDateTime.parse(text).toInstant().toEpochMilli()
    } catch (_: DateTimeParseException) {
        null
    }
}

private fun optInt(o: JSONObject, key: String): Int? = if (o.has(key) && !o.isNull(key)) o.optInt(key) else null

private fun optLong(o: JSONObject, key: String): Long? {
    if (!o.has(key) || o.isNull(key)) return null
    return when (val raw = o.opt(key)) {
        is Number -> raw.toLong()
        is String -> raw.toLongOrNull()
        else -> null
    }
}

private fun fraction(o: JSONObject, key: String): Double = o.optDouble(key, 0.0).let { if (it.isNaN()) 0.0 else it.coerceIn(0.0, 1.0) }

internal fun JSONArray?.objects(): List<JSONObject> =
    if (this == null) emptyList() else (0 until length()).mapNotNull { optJSONObject(it) }
