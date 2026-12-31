using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.WeatherWarnings;
using ClaudeUsageTray.Tests.ViewModels;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using Xunit;
using Application = System.Windows.Application;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace ClaudeUsageTray.Tests.Views;

// v1.56.0(#224)에서 창 라벨(10.5→11.5)과 초기화 문구(10→11) 글씨를 키우자, 오른쪽 "퍼센트 · 초기화" 묶음이 넓어져
// 라벨 열(*)이 0폭으로 눌렸고 "7일 윈도우" 가 "25%" 위로 넘쳐 그려졌다(#234).
// 실제 팝업을 화면 밖에 띄워, 가장 긴 초기화 문구(절대 시각·추정 표기)에서도 라벨·퍼센트·초기화 문구가
// 겹치지 않고 잘리지 않는지 4개 언어로 본다. Loc 언어를 바꾸므로 WpfTests 컬렉션에서 직렬로 돈다.
[Collection("WpfTests")]
[Trait("Category", "Integration")]
public class WindowRowLayoutTests : IDisposable
{
    private readonly string _dir;

    public WindowRowLayoutTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "cut-window-row-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    // MainViewModelIntegrationTests.CreateViewModel 과 같은 격리 구성 — 개발자 PC 의 설정·자격 파일을 건드리지 않는다.
    private MainViewModel CreateViewModel()
    {
        if (Application.Current == null)
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        var credService = new CredentialService(Path.Combine(_dir, ".credentials.json"));
        var notifier = new NotificationService(() => null);
        var weather = new WeatherService();
        return new MainViewModel(new UsageApiService(credService), credService, new SessionMonitor(),
            new CodexUsageMonitor(), new OpenCodeUsageMonitor(), new AntigravityUsageMonitor(), notifier,
            new SettingsService(Path.Combine(_dir, "claude-usage-tray.json")), new UpdateService(),
            new HistoryService(_dir), new UsageSyncService(Path.Combine(_dir, "appdata")), weather,
            new WeatherAlertService(weather, notifier, () => new NotificationSettings(), Array.Empty<IWeatherWarningProvider>()));
    }

    public static TheoryData<string, bool> Cases()
    {
        var data = new TheoryData<string, bool>();
        foreach (var lang in new[] { "ko", "zh", "ja", "en" })
        {
            data.Add(lang, false);   // 보통: 상대 시간 + 절대 시각
            data.Add(lang, true);    // 가장 긴 경우: 추정 표기까지 붙음
        }
        return data;
    }

    // 자정 직전이라 초기화 시각이 다음 날로 넘어가 "MM/dd HH:mm" 의 긴 절대 시각이 붙는다.
    private static DateTimeOffset LateNight => new(DateTime.Today.AddHours(23).AddMinutes(50));

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task ClaudeWindowRows_LabelPercentAndResetDoNotOverlap(string lang, bool estimated)
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage(lang);
                vm.HideInactiveProviders = false;
                vm.FocusedProvider = UsageProviderKind.Claude;
                var c = vm.ClaudeVm;
                c.IsActive = true;
                c.HasQuotaData = true;
                c.ShortPercent = 1.0;   // "100%" — 퍼센트가 가장 넓은 경우
                c.LongPercent = 1.0;
                var now = LateNight;
                c.ShortReset = UsageCalculator.FormatResetLabel(now.AddHours(4).AddMinutes(59), estimated, true, now);
                c.LongReset = UsageCalculator.FormatResetLabel(now.AddDays(6).AddHours(23), false, true, now);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                AssertRowFits(popup, "ClaudeShort", requireSingleLine: false);
                AssertRowFits(popup, "ClaudeLong", requireSingleLine: false);
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    /// <summary>
    /// 화면 읽기 프로그램과 tools/test-app-ui.ps1(설치 파일을 실제로 켜 보는 CI)이 보는 접근성 트리(#403).
    /// 템플릿 안의 글자는 이 트리에 없으므로 게이지와 목록 줄이 값을 이름으로 말해야 한다. 창 제목도 그 검사가 창을 찾는 이름이다.
    /// </summary>
    [Fact]
    public async Task PopupTellsItsNumbersToScreenReaders()
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage("en");
                vm.HideInactiveProviders = false;
                vm.IsOpenCodeActive = true;
                vm.IsOpenCodeUsageEmpty = false;
                vm.OpenCodeInputLabel = "8.6M";
                vm.FocusedProvider = UsageProviderKind.Claude;
                var c = vm.ClaudeVm;
                c.IsActive = true;
                c.HasQuotaData = true;
                c.ShortPercent = 0.42;
                c.ShortReset = " · resets in 2h 13m";
                c.HasShortTimeline = true;
                c.ShortTimePercent = 0.2;
                c.ShortPace = GaugePace.From(0.2, 0.42, settled: true);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();
                Assert.Equal("Claude Usage", popup.Title);

                var lead = Assert.Single(Peers(popup), p => p.GetClassName() == nameof(QuotaGauge) && p.GetName().Contains("42"));
                Assert.Contains("resets in 2h 13m", lead.GetName());
                Assert.Contains("22 pts ahead of pace", lead.GetName());
                Assert.Equal(0.42, Assert.IsAssignableFrom<IRangeValueProvider>(lead.GetPattern(PatternInterface.RangeValue)).Value, 6);
                Assert.Contains(Peers(popup), p => p.GetAutomationControlType() == AutomationControlType.Button && p.GetName().StartsWith("Claude, 42"));

                var row = Peers(popup).First(p => p.GetAutomationControlType() == AutomationControlType.Button && p.GetName().StartsWith("OpenCode"));
                Assert.IsAssignableFrom<IInvokeProvider>(row.GetPattern(PatternInterface.Invoke));
                vm.FocusedProvider = UsageProviderKind.OpenCode;
                popup.UpdateLayout();
                Assert.Contains(Peers(popup), p => p.GetAutomationControlType() == AutomationControlType.Text && p.GetName() == "8.6M");
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    private static List<AutomationPeer> Peers(UsagePopup popup)
    {
        var found = new List<AutomationPeer>();
        void Walk(AutomationPeer peer)
        {
            peer.ResetChildrenCache();
            foreach (var child in peer.GetChildren() ?? [])
            {
                if (child.IsControlElement()) found.Add(child);
                Walk(child);
            }
        }
        Walk(UIElementAutomationPeer.CreatePeerForElement(popup));
        return found;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task CodexWindowRows_LabelPercentAndResetDoNotOverlap(string lang, bool estimated)
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage(lang);
                vm.HideInactiveProviders = false;
                vm.IsCodexActive = true;
                vm.FocusedProvider = UsageProviderKind.Codex;
                vm.CodexShortWindowLabel = Loc.CodexWindowLabel(300);
                vm.CodexLongWindowLabel = Loc.CodexWindowLabel(10080);
                vm.CodexPercent = 1.0;
                vm.CodexLongPercent = 1.0;
                vm.IsCodexLongVisible = true;
                var now = LateNight;
                vm.CodexReset = UsageCalculator.FormatResetLabel(now.AddHours(4).AddMinutes(59), estimated, true, now);
                vm.CodexLongReset = UsageCalculator.FormatResetLabel(now.AddDays(6).AddHours(23), false, true, now);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                AssertRowFits(popup, "CodexShort", requireSingleLine: false);
                AssertRowFits(popup, "CodexLong", requireSingleLine: false);
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    // #86: Codex 조회 실패(세션 폴더 없음 등)는 트레이에 "사용 불가" 로만 보이고 팝업은 "사용 기록 없음" 처럼 보였다.
    // Claude·OpenCode 섹션처럼 팝업에도 사유를 오류 줄로 보이고, 오류가 없으면 줄이 자리를 차지하지 않는다.
    [Fact]
    public async Task CodexErrorLine_ShowsTheReason_OnlyWhenThereIsAnError()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                vm.HideInactiveProviders = false;
                vm.IsCodexActive = true;
                vm.FocusedProvider = UsageProviderKind.Codex;
                vm.CodexHasError = true;
                vm.CodexErrorMessage = Loc.CodexSourceNotFound;

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                var line = (TextBlock)popup.FindName("CodexErrorText");
                Assert.Equal(Visibility.Visible, line.Visibility);
                Assert.Equal(Loc.CodexSourceNotFound, line.Text);
                Assert.True(line.ActualHeight > 0);

                vm.CodexHasError = false;
                vm.CodexErrorMessage = "";
                popup.UpdateLayout();
                Assert.Equal(Visibility.Collapsed, line.Visibility);
                popup.Hide();
            }
            finally
            {
                vm.Dispose();
            }
        });
    }

    // #234 신고 화면 그대로(한국어, 10%·25%, 절대 시각 표시): 두 줄 모두 한 줄에 겹침 없이 들어가야 한다.
    [Fact]
    public async Task ClaudeWindowRows_ReportedKoreanCase_FitOnOneLine()
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage("ko");
                vm.HideInactiveProviders = false;
                vm.FocusedProvider = UsageProviderKind.Claude;
                var c = vm.ClaudeVm;
                c.IsActive = true;
                c.HasQuotaData = true;
                c.ShortPercent = 0.10;
                c.LongPercent = 0.25;
                var now = new DateTimeOffset(DateTime.Today.AddHours(23).AddMinutes(4));
                c.ShortReset = UsageCalculator.FormatResetLabel(now.AddMinutes(4).AddSeconds(1), false, true, now);
                c.LongReset = UsageCalculator.FormatResetLabel(now.AddDays(4).AddHours(22), false, true, now);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                AssertRowFits(popup, "ClaudeShort", requireSingleLine: true);
                AssertRowFits(popup, "ClaudeLong", requireSingleLine: true);
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    /// <summary>
    /// 게이지 머리줄(이름 · 초기화 · 퍼센트)에서 셋이 겹치지 않고, 이름·퍼센트는 잘리지 않으며, 초기화 문구는 줄 안에 다 들어가는지 본다.
    /// 잘리지 않았다 = 배치된 폭이 제약 없이 잰 폭 이상이다. 초기화 문구는 폭이 모자라면(일·영 라벨, 추정 표기 등)
    /// 오른쪽 정렬로 줄바꿈하도록 했으므로 <paramref name="requireSingleLine"/> 일 때만 한 줄 폭을 요구한다.
    /// </summary>
    private static void AssertRowFits(Window popup, string name, bool requireSingleLine) =>
        AssertRowFits(name, Assert.IsType<QuotaGauge>(popup.FindName(name)), requireSingleLine);

    private static void AssertRowFits(string prefix, QuotaGauge gauge, bool requireSingleLine)
    {
        var (label, percent, reset) = Parts(gauge);
        Assert.True(label.IsVisible, $"{prefix} label not visible");
        Assert.False(string.IsNullOrEmpty(reset.Text), $"{prefix} reset text empty");
        Assert.Equal(TextTrimming.None, label.TextTrimming);
        Assert.Equal(TextTrimming.None, reset.TextTrimming);   // 말줄임으로 시각을 숨기지 않는다

        foreach (var tb in requireSingleLine ? new[] { label, percent, reset } : new[] { label, percent })
            AssertWhole(prefix, tb);
        AssertInOrder(prefix, gauge.IsLead ? [percent, label, reset] : [label, reset, percent]);
    }

    private static (TextBlock Label, TextBlock Percent, TextBlock Reset) Parts(QuotaGauge gauge)
    {
        TextBlock Part(string name) => Assert.IsType<TextBlock>(gauge.Template.FindName(name, gauge));
        return (Part("PART_Label"), Part("PART_Percent"), Part("PART_Reset"));
    }

    private static void AssertWhole(string prefix, TextBlock tb)
    {
        var need = UnconstrainedWidth(tb);
        Assert.True(tb.ActualWidth + 0.5 >= need, $"{prefix} '{tb.Text}' squeezed: {tb.ActualWidth:F1} < {need:F1}");
    }

    /// <summary>왼쪽부터 차례로 놓이고, 이웃끼리 겹치지 않으며, 마지막까지 줄 안에 있다. 줄바꿈된 문구도 줄 높이 안이라 아래 막대를 덮지 않는다.</summary>
    private static void AssertInOrder(string prefix, TextBlock[] parts)
    {
        var row = (FrameworkElement)parts[0].Parent;
        double Left(FrameworkElement e) => e.TranslatePoint(new Point(0, 0), row).X;
        double Right(FrameworkElement e) => e.TranslatePoint(new Point(e.ActualWidth, 0), row).X;
        double Bottom(FrameworkElement e) => e.TranslatePoint(new Point(0, e.ActualHeight), row).Y;

        for (var i = 1; i < parts.Length; i++)
            Assert.True(Right(parts[i - 1]) <= Left(parts[i]) + 0.5,
                $"{prefix} '{parts[i - 1].Text}' overlaps '{parts[i].Text}': {Right(parts[i - 1]):F1} > {Left(parts[i]):F1}");
        Assert.True(Right(parts[^1]) <= row.ActualWidth + 0.5,
            $"{prefix} '{parts[^1].Text}' runs past the row: {Right(parts[^1]):F1} > {row.ActualWidth:F1}");
        Assert.All(parts, p => Assert.True(Bottom(p) <= row.ActualHeight + 0.5,
            $"{prefix} '{p.Text}' spills below the row: {Bottom(p):F1} > {row.ActualHeight:F1}"));
    }

    /// <summary>막대 두께는 큰 게이지와 줄 게이지 두 가지뿐이고, 그린 막대가 그 두께 그대로다(#316 — 한 공급자만 두 배 두꺼웠다).</summary>
    private static void AssertBarThickness(QuotaGauge gauge)
    {
        var track = Assert.IsType<GaugeTrack>(gauge.Template.FindName("PART_Track", gauge));
        Assert.Equal(gauge.IsLead ? 10 : 4, track.Thickness);
        var bars = FindDescendants<System.Windows.Controls.ProgressBar>(track).ToList();
        Assert.Equal(2, bars.Count);
        Assert.All(bars, b => Assert.Equal(track.Thickness, b.Height));
    }

    // OpenCode Go 공식 할당량 행(#237). 예전에는 라벨이 * 열이라 #234 와 같은 이유로 긴 초기화 문구에 눌릴 수 있었다.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task OpenCodeQuotaRows_LabelPercentAndResetDoNotOverlap(string lang, bool estimated)
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage(lang);
                vm.HideInactiveProviders = false;
                vm.IsOpenCodeActive = true;
                vm.FocusedProvider = UsageProviderKind.OpenCode;
                var now = LateNight;
                vm.OpenCodeVm.ApplySyncedWebUsage(new OpenCodeWebUsage
                {
                    ObservedAtUtc = DateTimeOffset.UtcNow,
                    Rolling = new OpenCodeQuotaWindow { UsagePercent = 1, ResetAt = now.AddHours(4).AddMinutes(59) },
                    Weekly = new OpenCodeQuotaWindow { UsagePercent = 1, ResetAt = now.AddDays(6).AddHours(23) },
                    Monthly = new OpenCodeQuotaWindow { UsagePercent = 1, ResetAt = now.AddDays(29).AddHours(23) },
                });
                // 가장 긴 문구(절대 시각 + 추정 표기)로 덮어쓴다.
                var o = vm.OpenCodeVm;
                o.RollingResetLabel = UsageCalculator.FormatResetLabel(now.AddHours(4).AddMinutes(59), estimated, true, now);
                o.WeeklyResetLabel = UsageCalculator.FormatResetLabel(now.AddDays(6).AddHours(23), estimated, true, now);
                o.MonthlyResetLabel = UsageCalculator.FormatResetLabel(now.AddDays(29).AddHours(23), estimated, true, now);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                AssertRowFits(popup, "OpenCodeRolling", requireSingleLine: false);
                AssertRowFits(popup, "OpenCodeWeekly", requireSingleLine: false);
                AssertRowFits(popup, "OpenCodeMonthly", requireSingleLine: false);
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    // DeepSeek(100milionseek) 섹션의 주 게이지(#316). 템플릿 안의 행이라 FindName 대신 시각 트리에서 찾는다.
    // 막대도 다른 공급자의 큰 게이지와 같은 두께인지 본다 — v1.70.1 은 Height="8" 로 덮어써 두 배 두꺼웠다.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task DeepSeekGaugeRow_LabelPercentAndResetDoNotOverlap(string lang, bool estimated)
    {
        _ = estimated; // 일일 창은 추정 표기가 없다 — 같은 언어 목록을 쓰려고 Cases 를 그대로 받는다.
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage(lang);
                vm.HideInactiveProviders = false;
                vm.FocusedProvider = MainViewModel.HmsFocusKey;
                vm.ShowAbsoluteResetTime = true;
                var now = LateNight;
                vm.HmsVm.Apply(new HmsReadResult(HmsReadState.Ok,
                    new HmsDailyUsage(400_000_000, 400_000_000, 0, 9_999, now.AddHours(9).AddMinutes(59), now.AddDays(1)), "k"),
                    now);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                var list = Assert.IsType<ItemsControl>(popup.FindName("HmsGaugeList"));
                var gauge = FindDescendants<QuotaGauge>(list).Single();
                Assert.True(gauge.IsLead);
                AssertRowFits("HmsGauge", gauge, requireSingleLine: false);
                AssertBarThickness(gauge);
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    // Antigravity 게이지 행(#345): 주 게이지 규칙(Auto 짧은 창 이름 + * DockPanel)과 미사용·크레딧 조건·하단 출처가
    // 4개 언어 + 절대 시각 표시에서도 겹치거나 잘리지 않는지 본다.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task AntigravityGaugeRows_LabelPercentAndResetDoNotOverlap(string lang, bool estimated)
    {
        _ = estimated;
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage(lang);
                vm.HideInactiveProviders = false;
                vm.IsAntigravityEnabled = true;
                vm.ShowAntigravityThirdPartyQuota = true;
                vm.ShowAbsoluteResetTime = true;
                vm.FocusedProvider = UsageProviderKind.Antigravity;

                var now = LateNight;
                vm.AntigravityVm.ApplyQuota(
                [
                    new AntigravityModelQuota
                    {
                        ModelId = "gemini-5h", TokenType = "5h", GroupName = "Gemini Models",
                        GroupDescription = "Models within this group: Gemini 4 Neon, Gemini 4 Carbon, Gemini 4 Argon, Gemini 4 Hydrogen, Gemini 3.8 Flash",
                        RemainingFraction = 0.0, ResetTime = now.AddHours(4).AddMinutes(59),
                    },
                    new AntigravityModelQuota
                    {
                        ModelId = "gemini-weekly", TokenType = "weekly", GroupName = "Gemini Models",
                        GroupDescription = "Models within this group: Gemini 4 Neon, Gemini 4 Carbon, Gemini 4 Argon, Gemini 4 Hydrogen, Gemini 3.8 Flash",
                        RemainingFraction = 0.94, ResetTime = now.AddDays(6).AddHours(23),
                    },
                    new AntigravityModelQuota
                    {
                        ModelId = "3p-5h", TokenType = "5h", GroupName = "Claude and GPT models",
                        GroupDescription = "Models within this group: Claude Opus 5.5, Claude Sonnet 5.5, GPT-OSS 120B",
                        RemainingFraction = 1.0, ResetTime = null,
                    },
                    new AntigravityModelQuota
                    {
                        ModelId = "gemini-argon-wtu-weekly", TokenType = "weekly", GroupName = "Gemini 4 Argon",
                        DisplayName = "Gemini 4 Argon Weekly Limit", RemainingFraction = 0.29, ResetTime = now.AddDays(6).AddHours(23),
                    },
                ], "Antigravity", "Google AI Pro", aiCredits: 17, aiCreditsMinimum: 50);

                vm.AntigravityHasData = true;
                vm.AntigravityPaidTierName = vm.AntigravityVm.PaidTierName;
                vm.AntigravityAiCreditsText = vm.AntigravityVm.AiCreditsText;
                vm.AntigravityAiCreditsNotice = vm.AntigravityVm.AiCreditsNotice;
                vm.AntigravityModels = vm.AntigravityVm.Models;
                vm.AntigravityPercent = vm.AntigravityVm.Percent;
                vm.AntigravityNote = Loc.ProviderAntigravityNote;
                vm.AntigravityDataSource = Loc.UsageSyncQuotaFromDevice("DESKTOP-HOME", "04/12 23:50");

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                var list = Assert.IsType<ItemsControl>(popup.FindName("AntigravityGaugeList"));
                var gauges = FindDescendants<QuotaGauge>(list).ToList();
                Assert.Equal(4, gauges.Count);
                Assert.Equal([true, false, false, false], gauges.Select(g => g.IsLead));   // 큰 게이지는 맨 위 하나
                for (var i = 0; i < gauges.Count; i++)
                {
                    AssertRowFits($"Antigravity[{i}]", gauges[i], requireSingleLine: false);
                    AssertBarThickness(gauges[i]);
                }

                var note = Assert.IsType<TextBlock>(popup.FindName("AntigravityNoteText"));
                var source = Assert.IsType<TextBlock>(popup.FindName("AntigravityDataSourceText"));
                var footer = (FrameworkElement)note.Parent;
                var noteBottom = note.TranslatePoint(new Point(0, note.ActualHeight), footer).Y;
                var sourceTop = source.TranslatePoint(new Point(0, 0), footer).Y;
                Assert.True(noteBottom <= sourceTop + 0.5, $"Antigravity note overlaps source: {noteBottom:F1} > {sourceTop:F1}");

                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    // #213: Codex 추가 한도(CodexAdditionalLimitList)는 "목록 행" 규칙(docs/UI_GUIDELINES.md 6절) — 이름은 * 열이라 길면
    // 말줄임 + 툴팁이 정상이지만, 퍼센트·초기화(절대 시각)는 잘리거나 줄 밖으로 넘치면 안 되고, 이름이 "…" 만 남을 만큼
    // 눌려서도 안 된다(#210·#234 와 같은 유형). 가장 긴 문구가 되게 자정 직전 + 절대 시각 + 긴 서버 한도 이름으로 본다.
    [Theory]
    [InlineData("ko")]
    [InlineData("zh")]
    [InlineData("ja")]
    [InlineData("en")]
    public async Task CodexAdditionalLimitRows_PercentAndResetStayWhole(string lang)
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            try
            {
                Loc.SetLanguage(lang);
                vm.HideInactiveProviders = false;
                vm.IsCodexActive = true;
                vm.FocusedProvider = UsageProviderKind.Codex;
                var now = LateNight;
                vm.CodexAdditionalLimits = CodexViewModel.BuildAdditionalLimitRows(
                [
                    new AdditionalQuotaWindow { LimitId = "codex_bengalfox", LimitName = "GPT-5.3-Codex-Spark-Research-Preview", UsagePercent = 1.0, ResetAt = now.AddHours(4).AddMinutes(59), WindowMinutes = 300 },
                    new AdditionalQuotaWindow { LimitId = "codex_bengalfox", LimitName = "GPT-5.3-Codex-Spark-Research-Preview", UsagePercent = 1.0, ResetAt = now.AddDays(6).AddHours(23), WindowMinutes = 10080 },
                    new AdditionalQuotaWindow { LimitId = "codex_image_gen", LimitName = "image_gen", UsagePercent = 0.05, ResetAt = now.AddDays(6).AddHours(23), WindowMinutes = 10080 },
                ], now, showAbsoluteResetTime: true);

                using var popup = new UsagePopup(vm);
                popup.Left = -10000;
                popup.Show();
                popup.UpdateLayout();

                var list = Assert.IsType<ItemsControl>(popup.FindName("CodexAdditionalLimitList"));
                Assert.Equal(3, list.Items.Count);
                for (var i = 0; i < list.Items.Count; i++)
                {
                    var item = (DependencyObject)list.ItemContainerGenerator.ContainerFromIndex(i);
                    AssertListRowFits($"CodexAdditional[{i}]", FindDescendants<QuotaGauge>(item).Single());
                }
                popup.Hide();
            }
            finally
            {
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    // #253: 1366×768·150% 의 작업 영역(약 485 DIP)에서는 연결 창이 작업 영역 높이에 걸려 스크롤이 생긴다. QR 과 그 아래 남은 시간
    // 줄은 첫 화면 안에 있어야 휴대폰이 한 번에 읽는다 — QR 을 넘친 만큼 줄이고(최소 PairingQr.MinSideDip), 넉넉한 화면에서는 그대로 둔다.
    [Theory]
    [InlineData("ko", 485, true)]
    [InlineData("en", 485, true)]
    [InlineData("ja", 485, true)]
    [InlineData("ko", 2000, false)]
    public async Task MobileConnectWindow_KeepsTheQrOnTheFirstScreen(string lang, double maxHeight, bool shrinks)
    {
        var originalLang = Loc.CurrentLang;
        await WpfTestHost.RunAsync(() =>
        {
            var vm = CreateViewModel();
            MobileConnectWindow? window = null;
            try
            {
                Loc.SetLanguage(lang);
                window = new MobileConnectWindow(vm.Mobile)
                {
                    MaxHeight = maxHeight,
                    ShowActivated = false,
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -20000,
                    Top = 0,
                };
                window.Show();
                window.UpdateLayout();

                var scroll = Assert.IsType<ScrollViewer>(window.FindName("QrScroll"));
                var countdown = Assert.IsType<TextBlock>(window.FindName("CountdownText"));
                var row = (FrameworkElement)countdown.Parent;
                var bottom = row.TranslatePoint(new Point(0, row.ActualHeight), scroll).Y;

                if (shrinks)
                {
                    Assert.InRange(window.QrSideDip, PairingQr.MinSideDip, PairingQr.MaxSideDip - 1);
                    Assert.True(bottom <= scroll.ViewportHeight + 0.5,
                        $"QR runs below the first screen: {bottom:F1} > {scroll.ViewportHeight:F1}");
                }
                else
                {
                    Assert.Equal(PairingQr.MaxSideDip, window.QrSideDip);
                }
                var frame = Assert.IsType<Border>(window.FindName("QrFrame"));
                Assert.Equal(window.QrSideDip + frame.Padding.Left + frame.Padding.Right, frame.ActualWidth, 1);
            }
            finally
            {
                window?.Close();
                Loc.SetLanguage(originalLang);
                vm.Dispose();
            }
        });
    }

    /// <summary>목록 행이 이름에 남겨야 하는 최소 폭 — 이보다 좁으면 "GPT-5…" 정도도 못 보여 무슨 한도인지 알 수 없다.</summary>
    private const double MinListRowNameWidth = 48;

    /// <summary>
    /// 목록 행(이름 * 열 + 초기화·퍼센트 Auto): 초기화·퍼센트는 잘리지 않고 줄 안에 있고, 이름과 겹치지 않으며, 이름은 말줄임하더라도
    /// <see cref="MinListRowNameWidth"/> 이상 보이고 전체 이름을 툴팁 첫 줄로 준다.
    /// </summary>
    private static void AssertListRowFits(string prefix, QuotaGauge gauge)
    {
        Assert.True(gauge.TrimLabel);
        var (name, percent, reset) = Parts(gauge);
        Assert.False(string.IsNullOrEmpty(reset.Text), $"{prefix} reset text empty");
        Assert.Equal(TextTrimming.None, reset.TextTrimming);
        Assert.Equal(TextTrimming.CharacterEllipsis, name.TextTrimming);
        Assert.Equal(name.Text, (name.ToolTip as string)?.Split('\n')[0]);

        AssertWhole(prefix, percent);
        AssertWhole(prefix, reset);
        Assert.True(name.ActualWidth + 0.5 >= Math.Min(MinListRowNameWidth, UnconstrainedWidth(name)),
            $"{prefix} name '{name.Text}' squeezed to {name.ActualWidth:F1}");
        AssertInOrder(prefix, [name, reset, percent]);
        AssertBarThickness(gauge);
    }

    private static IEnumerable<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in FindDescendants<T>(child)) yield return nested;
        }
    }

    private static double UnconstrainedWidth(TextBlock source)
    {
        var probe = new TextBlock
        {
            Text = source.Text,
            FontFamily = source.FontFamily,
            FontSize = source.FontSize,
            FontWeight = source.FontWeight,
            FontStyle = source.FontStyle,
        };
        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize.Width;
    }
}
