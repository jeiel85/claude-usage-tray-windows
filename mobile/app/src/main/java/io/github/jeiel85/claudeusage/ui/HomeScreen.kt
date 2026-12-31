package io.github.jeiel85.claudeusage.ui

import android.text.format.DateUtils
import java.text.NumberFormat
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Delete
import androidx.compose.material.icons.filled.Edit
import androidx.compose.material.icons.filled.MoreVert
import androidx.compose.material.icons.filled.Notifications
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Badge
import androidx.compose.material3.BadgedBox
import androidx.compose.material3.Button
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.pluralStringResource
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.ProgressBarRangeInfo
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.progressBarRangeInfo
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.semantics.stateDescription
import androidx.compose.ui.text.SpanStyle
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.buildAnnotatedString
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.text.withStyle
import androidx.compose.ui.layout.Layout
import androidx.compose.ui.unit.Constraints
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import io.github.jeiel85.claudeusage.R
import io.github.jeiel85.claudeusage.data.AppPrefs
import io.github.jeiel85.claudeusage.data.PcNames
import io.github.jeiel85.claudeusage.domain.AccountAggregator
import io.github.jeiel85.claudeusage.domain.AccountCard
import io.github.jeiel85.claudeusage.domain.CreditText
import io.github.jeiel85.claudeusage.domain.Pace
import io.github.jeiel85.claudeusage.domain.PaceKind
import io.github.jeiel85.claudeusage.domain.PcConnection
import io.github.jeiel85.claudeusage.domain.PcStatus
import io.github.jeiel85.claudeusage.domain.PcVersions
import io.github.jeiel85.claudeusage.net.CodexCredits
import io.github.jeiel85.claudeusage.net.ConsoleCredits
import io.github.jeiel85.claudeusage.net.Gauge
import io.github.jeiel85.claudeusage.net.GaugeKind
import io.github.jeiel85.claudeusage.push.NotificationHistoryLog
import io.github.jeiel85.claudeusage.update.AppUpdates
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch

/**
 * Two tabs over the same live data: Accounts (what the user asked for — usage per account, merged
 * across PCs) and PCs (connection health and removal). Settings — notifications, display, updates,
 * about — open from the gear in the top bar (#230).
 *
 * Tabs are pages of a [HorizontalPager], so a sideways swipe moves between them as well as a tap on
 * the segmented control. Each page keeps its own list (and scroll position): swiping back to Accounts after
 * checking a PC returns to the same card instead of the top.
 */
@Composable
fun HomeScreen(
    status: Map<String, PcStatus>,
    onAdd: () -> Unit,
    onRemove: (String) -> Unit,
    /** This phone's own name for a PC (#271); a blank name clears it. */
    onRename: (pcId: String, alias: String) -> Unit,
    onSettings: () -> Unit,
    onHistory: () -> Unit,
    initialPage: Int = 0,
    /** Showing [io.github.jeiel85.claudeusage.domain.SampleData] instead of paired PCs (#261): a banner says so and offers [onEndSample]. */
    sample: Boolean = false,
    /** Empty screen's "Try with sample data"; null hides the button. */
    onTrySample: (() -> Unit)? = null,
    onEndSample: () -> Unit = {},
) {
    // rememberPagerState is saveable: the open tab survives rotation and process death like before.
    val pager = rememberPagerState(initialPage = initialPage, pageCount = { TAB_COUNT })
    val scope = rememberCoroutineScope()
    // Re-evaluate "resets in" / "x min ago" without waiting for the next frame from a PC.
    var now by remember { mutableLongStateOf(System.currentTimeMillis()) }
    LaunchedEffect(Unit) {
        while (true) {
            delay(30_000)
            now = System.currentTimeMillis()
        }
    }
    val pcs = status.values.sortedBy { it.pc.displayName.lowercase() }
    // Cards with nothing to show (no gauge, no tokens today) stay off the Accounts tab (#326).
    val cards = remember(status, now) { AccountAggregator.aggregate(pcs.map { it.toView() }, now).filter(AccountAggregator::hasUsage) }
    val live = pcs.count { it.connection == PcConnection.LIVE }

    Column(Modifier.fillMaxSize().background(Palette.Bg).statusBarsPadding()) {
        Row(Modifier.fillMaxWidth().padding(start = 20.dp, end = 4.dp, top = 12.dp, bottom = 8.dp), verticalAlignment = Alignment.CenterVertically) {
            Column(Modifier.weight(1f)) {
                Text(stringResource(R.string.app_name), color = Palette.Text, fontSize = 24.sp, fontWeight = FontWeight.Bold)
                if (pcs.isNotEmpty()) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Box(Modifier.size(7.dp).clip(CircleShape).background(if (live > 0) Palette.Ok else Palette.TextDim))
                        Spacer(Modifier.width(6.dp))
                        Text(stringResource(R.string.home_live_summary, live, pcs.size), color = Palette.TextSoft, fontSize = 12.sp)
                    }
                }
            }
            IconButton(onClick = onAdd) {
                Icon(Icons.Filled.Add, contentDescription = stringResource(R.string.add_pc), tint = Palette.TextSoft)
            }
            NotificationBell(onHistory)
            // Settings (#230): notifications, display, updates, about — the gear is where people look for them.
            IconButton(onClick = onSettings) {
                Icon(Icons.Filled.Settings, contentDescription = stringResource(R.string.settings_title), tint = Palette.TextSoft)
            }
        }
        // New app version (#228): one line above the tabs, only when there is something to install.
        AppUpdates.Banner(Modifier.padding(horizontal = 16.dp, vertical = 4.dp))
        // Old package still installed (#254): it would double every alert and never update into this app.
        LegacyAppNotice(Modifier.padding(horizontal = 16.dp, vertical = 4.dp))
        if (sample) SampleBanner(onEndSample, Modifier.padding(horizontal = 16.dp, vertical = 4.dp))
        if (pcs.isEmpty()) {
            EmptyState(onAdd, onTrySample)
            return@Column
        }
        SegmentedTabs(
            titles = listOf(stringResource(R.string.tab_accounts), stringResource(R.string.tab_pcs)),
            selected = pager.currentPage,
            onSelect = { scope.launch { pager.animateScrollToPage(it) } },
            modifier = Modifier.padding(horizontal = 16.dp, vertical = 8.dp),
        )
        HorizontalPager(state = pager, modifier = Modifier.fillMaxSize(), key = { it }) { page ->
            LazyColumn(
                Modifier.fillMaxSize().navigationBarsPadding(),
                contentPadding = PaddingValues(start = 16.dp, end = 16.dp, top = 8.dp, bottom = 24.dp),
                verticalArrangement = Arrangement.spacedBy(12.dp),
            ) {
                when (page) {
                    TAB_ACCOUNTS -> {
                        if (cards.isEmpty()) item { Hint(stringResource(R.string.no_usage_yet)) }
                        items(cards, key = { it.key }) { AccountCardView(it, now) }
                    }
                    else -> {
                        items(pcs, key = { it.pc.pcId }) { PcRow(it, now, onRemove, onRename) }
                        item(key = "add") { AddPcRow(onAdd) }
                    }
                }
            }
        }
    }
}

/** Notification center (#235) with the number of alerts that arrived since it was last opened. */
@Composable
private fun NotificationBell(onClick: () -> Unit) {
    val history = LocalHistory.current
    val entries by history.entries.collectAsStateWithLifecycle()
    val lastSeen by history.lastSeenMs.collectAsStateWithLifecycle()
    val unread = NotificationHistoryLog.unreadCount(entries, lastSeen)
    val description = if (unread > 0) pluralStringResource(R.plurals.history_unread, unread, unread) else stringResource(R.string.history_title)
    IconButton(onClick = onClick) {
        BadgedBox(badge = {
            if (unread > 0) Badge(containerColor = Palette.Primary, contentColor = Palette.OnPrimary) { Text(if (unread > 99) "99+" else unread.toString()) }
        }) {
            Icon(Icons.Filled.Notifications, contentDescription = description, tint = Palette.TextSoft)
        }
    }
}

private const val TAB_ACCOUNTS = 0
private const val TAB_COUNT = 2

/**
 * Input : 초기화 시각, 지금(epoch ms)
 * Output: "2h 13m 후 초기화" 또는 (설정 → 화면) "오후 3:20 초기화"·"11월 16일 (일) 오전 9:00 초기화"
 * 핵심 로직: 시각 표시는 기기의 12/24시간 설정과 언어를 따른다(DateUtils). 오늘이 아니면 날짜를 붙인다 — 7일 창의 초기화는
 *           며칠 뒤라 시각만으로는 언제인지 알 수 없다. 길어야 한 달 뒤라 연도는 뺀다(DateUtils 는 내년 날짜에 저절로 붙인다, #409).
 */
@Composable
private fun resetText(resetAtMs: Long, now: Long): String {
    if (!AppPrefs.absoluteResetTime) return stringResource(R.string.reset_in, compactDuration(resetAtMs - now))
    val context = LocalContext.current
    val flags = if (DateUtils.isToday(resetAtMs)) {
        DateUtils.FORMAT_SHOW_TIME
    } else {
        DateUtils.FORMAT_SHOW_TIME or DateUtils.FORMAT_SHOW_DATE or DateUtils.FORMAT_ABBREV_MONTH or
            DateUtils.FORMAT_SHOW_WEEKDAY or DateUtils.FORMAT_ABBREV_WEEKDAY or DateUtils.FORMAT_NO_YEAR
    }
    return stringResource(R.string.reset_at, DateUtils.formatDateTime(context, resetAtMs, flags))
}

/** Sample mode (#261): the cards below are made up, not the user's PCs. */
@Composable
private fun SampleBanner(onEnd: () -> Unit, modifier: Modifier = Modifier) {
    Row(
        modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(12.dp))
            .background(Palette.Warn.copy(alpha = 0.18f))
            .padding(start = 16.dp, end = 4.dp, top = 4.dp, bottom = 4.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Text(
            stringResource(R.string.sample_banner),
            color = Palette.Text,
            fontSize = 12.sp,
            lineHeight = 17.sp,
            modifier = Modifier.weight(1f).padding(vertical = 8.dp),
        )
        TextButton(onClick = onEnd) { Text(stringResource(R.string.sample_end)) }
    }
}

@Composable
private fun EmptyState(onAdd: () -> Unit, onTrySample: (() -> Unit)?) {
    Column(Modifier.fillMaxSize().padding(32.dp), verticalArrangement = Arrangement.Center, horizontalAlignment = Alignment.CenterHorizontally) {
        Box(
            Modifier.size(64.dp).clip(RoundedCornerShape(16.dp)).background(Palette.Raised),
            contentAlignment = Alignment.Center,
        ) {
            Icon(Icons.Filled.Add, contentDescription = null, tint = Palette.Text, modifier = Modifier.size(32.dp))
        }
        Spacer(Modifier.height(20.dp))
        Text(stringResource(R.string.empty_title), color = Palette.Text, fontSize = 19.sp, fontWeight = FontWeight.SemiBold)
        Spacer(Modifier.height(10.dp))
        Text(stringResource(R.string.empty_body), color = Palette.TextSoft, fontSize = 14.sp, lineHeight = 20.sp, textAlign = TextAlign.Center)
        Spacer(Modifier.height(24.dp))
        Button(onClick = onAdd, modifier = Modifier.height(48.dp)) { Text(stringResource(R.string.add_pc), fontSize = 15.sp) }
        if (onTrySample != null) {
            Spacer(Modifier.height(8.dp))
            TextButton(onClick = onTrySample) { Text(stringResource(R.string.sample_try), fontSize = 14.sp) }
        }
    }
}

@Composable
private fun Hint(text: String) {
    Text(text, color = Palette.TextSoft, fontSize = 13.sp, modifier = Modifier.padding(8.dp))
}

/**
 * One account across every PC that reports it. Mark, name and plan on top; the first window as one large gauge with its pace
 * in words ([LeadGauge]), the rest as two-line rows; then today's totals and the PCs.
 */
@OptIn(ExperimentalLayoutApi::class)
@Composable
internal fun AccountCardView(card: AccountCard, now: Long) {
    val context = LocalContext.current
    val name = providerName(card.provider)
    val color = Palette.forProvider(card.provider)
    Card {
        Column(verticalArrangement = Arrangement.spacedBy(16.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Monogram(providerMark(card.provider), color)
                Spacer(Modifier.width(12.dp))
                Column(Modifier.weight(1f)) {
                    if (card.planType.isNotBlank()) {
                        // A long plan ("GOOGLE AI PRO") at a large font size goes under the name instead of breaking in two.
                        BesideOrBelow(
                            gap = 8.dp,
                            centered = true,
                            belowAtEnd = false,
                            start = { Text(name, color = Palette.Text, fontSize = 17.sp, fontWeight = FontWeight.SemiBold) },
                            end = { Chip(card.planType.uppercase(), Palette.TextSoft, Palette.Raised) },
                        )
                    } else {
                        Text(name, color = Palette.Text, fontSize = 17.sp, fontWeight = FontWeight.SemiBold)
                    }
                    if (card.label.isNotBlank()) {
                        Text(card.label, color = Palette.TextSoft, fontSize = 12.sp, maxLines = 1, overflow = TextOverflow.Ellipsis)
                    }
                    if (!card.accountScoped) {
                        Text(stringResource(R.string.device_scope_note), color = Palette.TextDim, fontSize = 11.sp)
                    }
                }
            }

            val authFailed = AccountAggregator.authFailedOn(card)
            if (card.gauges.isEmpty()) {
                // A rejected key says why there is nothing better than "no quota yet" does.
                if (authFailed.isEmpty() && card.quota?.aiCredits == null &&
                    card.consoleCredits == null && card.codexCredits == null
                ) {
                    Text(stringResource(R.string.no_quota), color = Palette.TextDim, fontSize = 12.sp)
                }
            } else if (card.gauges.any { it.group.isNotBlank() }) {
                val sections = remember(card.gauges) { groupGauges(card.gauges) }
                Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                    sections.forEachIndexed { index, section ->
                        if (index > 0) HorizontalDivider(color = Palette.CardBorder)
                        if (section.groupKey.isNotBlank()) {
                            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
                                val first = section.gauges.first()
                                val desc = section.gauges.firstNotNullOfOrNull { it.groupDescription.takeIf(String::isNotBlank) }
                                Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
                                    Text(
                                        localizedAntigravityGroup(first),
                                        color = Palette.Text,
                                        fontSize = 14.sp,
                                        fontWeight = FontWeight.SemiBold,
                                    )
                                    if (desc != null) {
                                        Text(desc, color = Palette.TextDim, fontSize = 11.sp, lineHeight = 15.sp)
                                    }
                                }
                                section.gauges.forEachIndexed { i, g ->
                                    if (index == 0 && i == 0) LeadGauge(g, now, color, compactLabel = true) else GaugeRow(g, now, color, compactLabel = true)
                                }
                            }
                        } else {
                            Gauges(section.gauges, now, color, lead = index == 0)
                        }
                    }
                }
            } else {
                Gauges(card.gauges, now, color, lead = true)
            }
            if (authFailed.isNotEmpty()) {
                Text(
                    stringResource(R.string.auth_failed_note, authFailed.joinToString(", ") { it.pcName }),
                    color = Palette.Warn,
                    fontSize = 12.sp,
                )
            }
            card.quota?.extraCreditsLabel?.takeIf { it.isNotBlank() }?.let {
                Text(it, color = Palette.TextSoft, fontSize = 12.sp)
            }
            card.consoleCredits?.let { ConsoleCreditsRow(it, now) }
            card.codexCredits?.let { CodexCreditsRow(it) }
            card.quota?.aiCredits?.let { credits ->
                val formattedCredits = remember(credits) { NumberFormat.getIntegerInstance().format(credits) }
                Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
                    Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
                        Text(
                            stringResource(R.string.antigravity_ai_credits),
                            color = Palette.TextSoft,
                            fontSize = 12.sp,
                            modifier = Modifier.weight(1f),
                        )
                        Text(
                            formattedCredits,
                            color = Palette.Text,
                            fontSize = 13.sp,
                            fontWeight = FontWeight.SemiBold,
                            style = TextStyle(fontFeatureSettings = "tnum"),
                        )
                    }
                    val min = card.quota.aiCreditsMinimum
                    if (min != null && min > 0 && credits < min) {
                        val formattedMin = remember(min) { NumberFormat.getIntegerInstance().format(min) }
                        Text(
                            stringResource(R.string.antigravity_ai_credits_min, formattedMin),
                            color = Palette.TextDim,
                            fontSize = 11.sp,
                        )
                    }
                }
            }

            HorizontalDivider(color = Palette.CardBorder)
            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
                card.today?.let {
                    Text(
                        stringResource(R.string.today_tokens, compactNumber(it.totalTokens), it.sessionCount),
                        color = Palette.TextSoft,
                        fontSize = 13.sp,
                    )
                }
                FlowRow(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    card.devices.forEach { d -> DeviceChip(d.pcName, d.online) }
                }
                if (card.quotaFromPcName != null && card.quotaObservedAtMs != null && card.devices.size > 1) {
                    Text(
                        stringResource(R.string.quota_from, card.quotaFromPcName, ago(context, card.quotaObservedAtMs, now)),
                        color = Palette.TextDim,
                        fontSize = 11.sp,
                    )
                }
            }
        }
    }
}

/**
 * Console promotional credits (#365), as the PC popup shows them: name and expiry, "remaining / granted" at the
 * right, and a bar of the used share with the grant→expiry time-line.
 */
@Composable
private fun ConsoleCreditsRow(credits: ConsoleCredits, now: Long) {
    val amount = stringResource(
        R.string.console_credits_amount,
        CreditText.money(credits.remainingMinor, credits.currency, credits.exponent),
        CreditText.money(credits.grantedMinor, credits.currency, credits.exponent),
    )
    val expiry = credits.expiresAtMs?.let { stringResource(R.string.console_credits_expires, CreditText.monthDay(it)) }
    val label = buildAnnotatedString {
        withStyle(SpanStyle(color = Palette.Text, fontWeight = FontWeight.Medium, fontSize = 14.sp)) {
            append(stringResource(R.string.console_credits))
        }
        if (expiry != null) {
            append("   ")
            withStyle(SpanStyle(color = Palette.TextDim, fontSize = 12.sp)) { append(expiry) }
        }
    }
    Column(Modifier.semantics(mergeDescendants = true) {}, verticalArrangement = Arrangement.spacedBy(8.dp)) {
        BesideOrBelow(
            gap = 12.dp,
            wholeStart = true, // Korean and Japanese may break anywhere: "01-20 만|료"
            start = { Text(label) },
            end = {
                Text(
                    amount,
                    color = Palette.Text,
                    fontSize = 13.sp,
                    fontWeight = FontWeight.SemiBold,
                    textAlign = TextAlign.End,
                    style = TextStyle(fontFeatureSettings = "tnum"),
                )
            },
        )
        UsageBar(credits.usedFraction, credits.timeProgress(now), Palette.forProvider("claude"))
    }
}

/**
 * [start] and [end] on one line — or, when [end] would squeeze [start] to a sliver, [end] on its own line under it (#367).
 * Long amounts ("1,234,567 KRW left / 2,000,000 KRW") or a large font size otherwise broke the name next to it in the
 * middle of a word ("Console cred|its", "GOOGLE AI P|RO" — ScreenLayoutTest). [start] stays beside [end] while it gets at
 * least its longest word and a third of the row.
 *
 * [belowAtEnd]: on one line [end] sits at the right edge and, below, right-aligned (an amount); otherwise it follows
 * [start] and, below, starts at the left (a chip after a name). [centered] centres the two on one line instead of
 * aligning their bottoms. [wholeStart] keeps them on one line only while [start] needs no line break at all.
 */
@Composable
private fun BesideOrBelow(
    gap: Dp,
    start: @Composable () -> Unit,
    end: @Composable () -> Unit,
    belowAtEnd: Boolean = true,
    centered: Boolean = false,
    wholeStart: Boolean = false,
) {
    Layout(contents = listOf(start, end)) { (startPart, endPart), constraints ->
        val first = startPart.single()
        val second = endPart.single()
        val width = constraints.maxWidth
        val gapPx = gap.roundToPx()
        val loose = constraints.copy(minWidth = 0, minHeight = 0)
        val endWidth = minOf(second.maxIntrinsicWidth(Constraints.Infinity), width)
        val startRoom = width - endWidth - gapPx
        val beside = startRoom >= (if (wholeStart) first.maxIntrinsicWidth(Constraints.Infinity) else first.minIntrinsicWidth(Constraints.Infinity)) && startRoom >= width / 3
        if (beside) {
            val endPlaced = second.measure(loose.copy(maxWidth = endWidth))
            val startPlaced = first.measure(loose.copy(maxWidth = startRoom))
            val height = maxOf(startPlaced.height, endPlaced.height)
            fun top(h: Int) = if (centered) (height - h) / 2 else height - h
            layout(width, height) {
                startPlaced.place(0, top(startPlaced.height))
                val x = if (belowAtEnd) width - endPlaced.width else startPlaced.width + gapPx
                endPlaced.place(x, top(endPlaced.height))
            }
        } else {
            val startPlaced = first.measure(loose)
            val endPlaced = second.measure(loose)
            layout(width, startPlaced.height + endPlaced.height) {
                startPlaced.place(0, 0)
                endPlaced.place(if (belowAtEnd) width - endPlaced.width else 0, startPlaced.height)
            }
        }
    }
}

/** Codex credit balance (#365) — one line like the Google AI credits row. */
@Composable
private fun CodexCreditsRow(credits: CodexCredits) {
    val value = if (credits.unlimited) {
        stringResource(R.string.codex_credits_unlimited)
    } else {
        stringResource(R.string.codex_credits_balance, CreditText.balance(credits.balance))
    }
    BesideOrBelow(
        gap = 12.dp,
        centered = true,
        start = { Text(stringResource(R.string.codex_credits), color = Palette.TextSoft, fontSize = 12.sp) },
        end = {
            Text(
                value,
                color = Palette.Text,
                fontSize = 13.sp,
                fontWeight = FontWeight.SemiBold,
                textAlign = TextAlign.End,
                style = TextStyle(fontFeatureSettings = "tnum"),
            )
        },
    )
}

@Composable
private fun DeviceChip(name: String, online: Boolean) {
    Row(
        Modifier.clip(RoundedCornerShape(50)).background(Palette.Raised).padding(horizontal = 10.dp, vertical = 5.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Box(Modifier.size(6.dp).clip(CircleShape).background(if (online) Palette.Ok else Palette.TextDim))
        Spacer(Modifier.width(6.dp))
        Text(name, color = if (online) Palette.Text else Palette.TextSoft, fontSize = 11.sp, maxLines = 1)
    }
}

/** 게이지 여러 개 — [lead] 면 첫 번째를 크게 그린다. */
@Composable
private fun Gauges(gauges: List<Gauge>, now: Long, color: Color, lead: Boolean) {
    Column(verticalArrangement = Arrangement.spacedBy(14.dp)) {
        gauges.forEachIndexed { i, g -> if (lead && i == 0) LeadGauge(g, now, color) else GaugeRow(g, now, color) }
    }
}

private data class GaugeSection(val groupKey: String, val gauges: List<Gauge>)

private fun groupGauges(gauges: List<Gauge>): List<GaugeSection> {
    val sections = mutableListOf<GaugeSection>()
    for (gauge in gauges) {
        val last = sections.lastOrNull()
        if (last != null && gauge.group.isNotBlank() && last.groupKey.equals(gauge.group, ignoreCase = true)) {
            sections[sections.lastIndex] = last.copy(gauges = last.gauges + gauge)
        } else {
            sections += GaugeSection(gauge.group, listOf(gauge))
        }
    }
    return sections
}

@Composable
private fun localizedAntigravityGroup(gauge: Gauge): String {
    val dash = gauge.bucketId.lastIndexOf('-')
    val groupKey = if (dash > 0) gauge.bucketId.substring(0, dash) else gauge.bucketId
    return when {
        groupKey.contains("image", ignoreCase = true) -> stringResource(R.string.antigravity_group_image)
        groupKey.equals("gemini", ignoreCase = true) -> stringResource(R.string.antigravity_group_gemini)
        groupKey.equals("3p", ignoreCase = true) -> stringResource(R.string.antigravity_group_3p)
        else -> gauge.group
    }
}

/** 창 이름 — [compact] 는 그룹 제목 아래라 모델 이름을 빼고 기간만 적는다. */
@Composable
private fun gaugeLabel(g: Gauge, compact: Boolean): String = if (compact) {
    windowLabel(g.windowMinutes) ?: g.name.substringAfter(" · ", g.name)
} else {
    when (g.kind) {
        GaugeKind.SHORT, GaugeKind.LONG -> windowLabel(g.windowMinutes) ?: if (g.kind == GaugeKind.SHORT) "5h" else "7d"
        GaugeKind.EXTRA -> stringResource(R.string.gauge_extra)
        GaugeKind.NAMED -> g.name
    }
}

@Composable
private fun gaugeReset(g: Gauge, now: Long, compact: Boolean): String? =
    g.resetAtMs?.let { resetText(it, now) } ?: if (compact && g.usage <= 0.0) stringResource(R.string.gauge_unused) else null

/** 게이지 아래 한 문장 — PC 팝업과 같은 말("시간보다 13%p 여유"). */
@Composable
private fun paceSentence(pace: Pace): String = when (pace.kind) {
    PaceKind.MEASURING -> stringResource(R.string.pace_measuring)
    PaceKind.UNDER -> stringResource(R.string.pace_under, pace.points)
    PaceKind.ON_PACE -> stringResource(R.string.pace_on)
    PaceKind.OVER -> stringResource(R.string.pace_over, pace.points)
}

/**
 * Input : 카드의 첫 게이지, 지금(epoch ms), 서비스 색
 * Output: 큰 퍼센트와 창 이름 | 초기화 시각, 굵은 막대, 페이스 한 문장 — PC 팝업의 주 게이지(QuotaGauge IsLead)와 같은 구성(#403)
 * 핵심 로직: 카드를 여는 이유가 이 값 하나라 카드에서 가장 크게 둔다. 초기화 문구가 길면(날짜·큰 글자) 다음 줄로 내린다.
 */
@Composable
private fun LeadGauge(g: Gauge, now: Long, color: Color, compactLabel: Boolean = false) {
    val label = gaugeLabel(g, compactLabel)
    val reset = gaugeReset(g, now, compactLabel)
    val time = g.timeProgress(now)
    val pace = Pace.of(g.usage, time)
    val value = buildAnnotatedString {
        withStyle(SpanStyle(color = Palette.usageText(g.usage), fontWeight = FontWeight.Bold, fontSize = 34.sp, fontFeatureSettings = "tnum")) {
            append("${(g.usage * 100).toInt()}%")
        }
        append("  ")
        withStyle(SpanStyle(color = Palette.Text, fontWeight = FontWeight.Medium, fontSize = 15.sp)) { append(label) }
    }
    Column(Modifier.semantics(mergeDescendants = true) {}) {
        if (reset != null) {
            BesideOrBelow(
                gap = 12.dp,
                start = { Text(value) },
                end = { Text(reset, color = Palette.TextSoft, fontSize = 12.sp, textAlign = TextAlign.End, modifier = Modifier.padding(bottom = 6.dp)) },
            )
        } else {
            Text(value)
        }
        Spacer(Modifier.height(6.dp))
        UsageBar(g.usage, time, color, over = pace?.kind == PaceKind.OVER, thickness = 10.dp)
        if (pace != null) {
            Spacer(Modifier.height(9.dp))
            Text(
                paceSentence(pace),
                color = if (pace.kind == PaceKind.OVER) Palette.Warn else Palette.TextSoft,
                fontSize = 13.sp,
            )
        }
    }
}

/**
 * Input : 게이지 1개, 지금(epoch ms), 서비스 색
 * Output: 두 줄 — 위는 (창 이름 + 초기화 시각 | 퍼센트), 아래는 막대
 * 핵심 로직: 초기화 문구를 이름과 같은 줄에 붙여 세 줄을 두 줄로 줄인다. 긴 문구(날짜가 붙은 시각, 긴 모델 이름)는 말줄임 없이
 *           줄바꿈한다 — 시각이 잘리면 언제 초기화되는지 알 수 없다.
 */
@Composable
private fun GaugeRow(g: Gauge, now: Long, color: Color, compactLabel: Boolean = false) {
    val label = gaugeLabel(g, compactLabel)
    val reset = gaugeReset(g, now, compactLabel)
    val time = g.timeProgress(now)
    val text = buildAnnotatedString {
        withStyle(SpanStyle(color = Palette.Text, fontWeight = FontWeight.Medium, fontSize = 14.sp)) { append(label) }
        if (reset != null) {
            append("   ")
            withStyle(SpanStyle(color = Palette.TextDim, fontSize = 12.sp)) { append(reset) }
        }
    }
    // One TalkBack stop per row: name and reset, then the bar's "42% used, 60% of the period elapsed" (#272).
    Column(Modifier.semantics(mergeDescendants = true) {}, verticalArrangement = Arrangement.spacedBy(7.dp)) {
        Row(verticalAlignment = Alignment.Bottom) {
            Text(text, modifier = Modifier.weight(1f))
            Spacer(Modifier.width(12.dp))
            Text(
                "${(g.usage * 100).toInt()}%",
                color = Palette.usageText(g.usage),
                fontSize = 15.sp,
                fontWeight = FontWeight.SemiBold,
                style = TextStyle(fontFeatureSettings = "tnum"),
            )
        }
        UsageBar(g.usage, time, color, over = Pace.of(g.usage, time)?.kind == PaceKind.OVER)
    }
}

/**
 * Input : 사용률(0..1), 창 경과율(0..1, 모르면 null), 서비스 색, 시간보다 앞섰는지([over]), 막대 두께
 * Output: 막대와 그 위의 시간선 — PC 팝업과 같은 뜻의 세로 마커(#269). 앞섰으면 시간선까지는 서비스 색, 넘은 만큼은 경고색(#403).
 * 핵심 로직: 마커는 막대 위아래로 3dp 넘치게 그려 채워진 부분 위에서도 보이게 하고, 카드색 테두리로 막대색과 떼어 놓는다.
 *           바깥 Box 는 자르지 않고(넘친 부분이 보이도록) 막대 Box 만 둥글게 자른다 — 줄 높이는 그대로다.
 *           TalkBack 에는 진행 막대로 알리고 "42% 사용, 기간의 60% 지남" 처럼 두 값을 읽힌다(#272) — 마커는 눈으로만 보인다.
 */
@Composable
internal fun UsageBar(usage: Double, timeProgress: Double?, color: Color, over: Boolean = false, thickness: Dp = 6.dp) {
    val fraction = usage.toFloat().coerceIn(0f, 1f)
    val marker = timeProgress?.toFloat()?.coerceIn(0f, 1f)
    val usedPercent = (fraction * 100).toInt()
    val spoken = if (marker != null) {
        stringResource(R.string.gauge_a11y_time, usedPercent, (marker * 100).toInt())
    } else {
        stringResource(R.string.gauge_a11y, usedPercent)
    }
    Box(
        Modifier
            .fillMaxWidth()
            .height(thickness)
            .semantics {
                progressBarRangeInfo = ProgressBarRangeInfo(fraction, 0f..1f)
                stateDescription = spoken
            }
            .drawWithContent {
                drawContent()
                if (marker != null) {
                    val overhang = 3.dp.toPx()
                    val halo = 4.dp.toPx()
                    val x = (size.width * marker).coerceIn(halo / 2, size.width - halo / 2)
                    val top = Offset(x, -overhang)
                    val bottom = Offset(x, size.height + overhang)
                    drawLine(Palette.Card, top, bottom, strokeWidth = halo, cap = StrokeCap.Round)
                    drawLine(Palette.Text, top, bottom, strokeWidth = 2.dp.toPx(), cap = StrokeCap.Round)
                }
            },
    ) {
        Box(Modifier.fillMaxSize().clip(RoundedCornerShape(50)).background(Palette.Track)) {
            val ahead = over && marker != null
            if (fraction > 0f) BarFill(fraction, thickness, if (ahead) Palette.Warn else color)
            if (ahead && marker!! > 0f) BarFill(minOf(marker, fraction), thickness, color)
        }
    }
}

@Composable
private fun BarFill(fraction: Float, minWidth: Dp, color: Color) {
    Box(Modifier.fillMaxWidth(fraction).widthIn(min = minWidth).fillMaxHeight().clip(RoundedCornerShape(50)).background(color))
}

/** One paired PC: its state as a coloured chip, details below, rename and removal behind the overflow menu. */
@Composable
internal fun PcRow(s: PcStatus, now: Long, onRemove: (String) -> Unit, onRename: (String, String) -> Unit) {
    val context = LocalContext.current
    var menu by remember { mutableStateOf(false) }
    var confirm by remember { mutableStateOf(false) }
    var renaming by remember { mutableStateOf(false) }
    val (color, line) = when (s.connection) {
        PcConnection.LIVE -> Palette.Ok to stringResource(R.string.pc_live, s.endpointLabel ?: "")
        PcConnection.CONNECTING -> Palette.Warn to stringResource(R.string.pc_connecting)
        PcConnection.RETRYING -> Palette.Warn to stringResource(R.string.pc_retrying, s.retryInSeconds ?: 0)
        PcConnection.UNAUTHORIZED -> Palette.Danger to stringResource(R.string.pc_unauthorized)
        PcConnection.INCOMPATIBLE -> Palette.Danger to stringResource(R.string.pc_incompatible)
        PcConnection.OFFLINE -> Palette.TextSoft to stringResource(R.string.pc_offline)
    }
    Card {
        Row(verticalAlignment = Alignment.Top) {
            Column(Modifier.weight(1f).padding(top = 2.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Column {
                    Text(s.pc.displayName, color = Palette.Text, fontSize = 16.sp, fontWeight = FontWeight.SemiBold)
                    // With an alias the PC's own name still matters: it is what the PC and its other devices show.
                    if (s.pc.alias != null) {
                        Text(stringResource(R.string.pc_own_name, s.pc.name), color = Palette.TextDim, fontSize = 12.sp)
                    }
                }
                Chip(line, color, dot = true)
                if (s.connection == PcConnection.RETRYING && !s.detail.isNullOrBlank()) {
                    Text(s.detail, color = Palette.TextDim, fontSize = 11.sp, maxLines = 2, overflow = TextOverflow.Ellipsis)
                }
                val parts = buildList {
                    s.receivedAtMs?.let { add(context.getString(R.string.pc_last_received, ago(context, it, now))) }
                    s.snapshot?.let { add(context.getString(R.string.pc_providers, it.providers.size)) }
                    s.snapshot?.appVersion?.takeIf { it.isNotBlank() }?.let { add("v$it") }
                }
                if (parts.isNotEmpty()) Text(parts.joinToString(" · "), color = Palette.TextDim, fontSize = 12.sp)
                // #381: a PC paired only through the removed Cloudflare Tunnel (#379) has no path left. Retrying can't help,
                // so say what does.
                if (s.pc.endpoints.isEmpty() && s.connection != PcConnection.UNAUTHORIZED) {
                    Text(stringResource(R.string.pc_no_path), color = Palette.Warn, fontSize = 12.sp)
                }
                // #299, #363: an old PC behaves differently no matter what this app does — only updating the PC helps.
                // The line says what the update changes for that PC.
                s.snapshot?.appVersion?.let { version ->
                    val notice = when (PcVersions.outdated(version)) {
                        PcVersions.Outdated.RINGS_ROUTINE_ALERTS -> R.string.pc_outdated
                        PcVersions.Outdated.SPLITS_ACCOUNT_CARDS -> R.string.pc_outdated_cards
                        null -> null
                    }
                    if (notice != null) {
                        Text(stringResource(notice, version, PcVersions.RECOMMENDED_MIN), color = Palette.Warn, fontSize = 12.sp)
                    }
                }
            }
            Box {
                IconButton(onClick = { menu = true }, modifier = Modifier.offset(x = 8.dp, y = (-8).dp)) {
                    Icon(Icons.Filled.MoreVert, contentDescription = stringResource(R.string.more_options), tint = Palette.TextSoft)
                }
                AppDropdownMenu(expanded = menu, onDismissRequest = { menu = false }) {
                    DropdownMenuItem(
                        text = { Text(stringResource(R.string.rename_pc), color = Palette.Text, fontSize = 15.sp) },
                        leadingIcon = { Icon(Icons.Filled.Edit, contentDescription = null, tint = Palette.TextSoft) },
                        onClick = {
                            menu = false
                            renaming = true
                        },
                    )
                    DropdownMenuItem(
                        text = { Text(stringResource(R.string.remove_pc), color = Palette.Danger, fontSize = 15.sp) },
                        leadingIcon = { Icon(Icons.Filled.Delete, contentDescription = null, tint = Palette.Danger) },
                        onClick = {
                            menu = false
                            confirm = true
                        },
                    )
                }
            }
        }
    }
    if (confirm) {
        AlertDialog(
            onDismissRequest = { confirm = false },
            text = { Text(stringResource(R.string.remove_confirm, s.pc.displayName)) },
            confirmButton = {
                TextButton(onClick = {
                    confirm = false
                    onRemove(s.pc.pcId)
                }) { Text(stringResource(R.string.remove_pc), color = Palette.Danger) }
            },
            dismissButton = { TextButton(onClick = { confirm = false }) { Text(stringResource(R.string.cancel)) } },
        )
    }
    if (renaming) {
        RenameDialog(
            current = s.pc.alias.orEmpty(),
            pcName = s.pc.name,
            onDismiss = { renaming = false },
            onSave = { alias ->
                renaming = false
                onRename(s.pc.pcId, alias)
            },
        )
    }
}

/**
 * This phone's name for a PC (#271). Empty means "use the PC's name", which the field shows as its placeholder —
 * so clearing the field is how the alias goes away, without a separate reset button.
 */
@Composable
private fun RenameDialog(current: String, pcName: String, onDismiss: () -> Unit, onSave: (String) -> Unit) {
    var text by remember { mutableStateOf(current) }
    AlertDialog(
        onDismissRequest = onDismiss,
        title = { Text(stringResource(R.string.rename_pc_title)) },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedTextField(
                    value = text,
                    onValueChange = { if (it.length <= PcNames.MAX_ALIAS) text = it },
                    placeholder = { Text(pcName, maxLines = 1, overflow = TextOverflow.Ellipsis) },
                    singleLine = true,
                    modifier = Modifier.fillMaxWidth(),
                )
                Text(stringResource(R.string.rename_pc_hint), color = Palette.TextDim, fontSize = 12.sp)
            }
        },
        confirmButton = { TextButton(onClick = { onSave(text) }) { Text(stringResource(R.string.save)) } },
        dismissButton = { TextButton(onClick = onDismiss) { Text(stringResource(R.string.cancel)) } },
    )
}

/** The last row of the PC list: the same action as the + in the top bar, where a list of PCs ends. */
@Composable
private fun AddPcRow(onAdd: () -> Unit) {
    Box(
        Modifier
            .fillMaxWidth()
            .clip(CardShape)
            .border(1.dp, Palette.Line, CardShape)
            .clickable(role = Role.Button, onClick = onAdd)
            .padding(vertical = 16.dp),
        contentAlignment = Alignment.Center,
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            Icon(Icons.Filled.Add, contentDescription = null, tint = Palette.Text, modifier = Modifier.size(20.dp))
            Spacer(Modifier.width(8.dp))
            Text(stringResource(R.string.add_pc), color = Palette.Text, fontSize = 14.sp, fontWeight = FontWeight.SemiBold)
        }
    }
}
