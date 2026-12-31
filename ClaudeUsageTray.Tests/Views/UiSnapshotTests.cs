using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.WeatherWarnings;
using ClaudeUsageTray.Tests.ViewModels;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using Xunit;

namespace ClaudeUsageTray.Tests.Views;

/// <summary>
/// 창을 이미지로 렌더링해 UI 변경을 눈으로 확인한다(#224). 개발 환경(리눅스 컨테이너)에서는 WPF 를 띄울 수 없어
/// Windows CI 에서만 의미가 있다. <c>CUT_UI_SNAPSHOT_DIR</c> 가 없으면 아무것도 하지 않는다 — 일반 테스트 실행을 느리게
/// 하거나 개발자 PC 에 파일을 남기지 않게.
/// </summary>
[Collection("WpfTests")]
[Trait("Category", "UiSnapshot")]
public class UiSnapshotTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cut-ui-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private static string? OutputDir => Environment.GetEnvironmentVariable("CUT_UI_SNAPSHOT_DIR");

    [Fact]
    public async Task RenderMainWindows()
    {
        if (string.IsNullOrEmpty(OutputDir)) return;
        Directory.CreateDirectory(OutputDir);

        await WpfTestHost.RunAsync(() =>
        {
            var lang = Environment.GetEnvironmentVariable("CUT_UI_SNAPSHOT_LANG") ?? "ko";
            var vm = CreateViewModel();
            try
            {
                // 설정을 읽으며 언어가 "시스템"(CI 는 영어)으로 돌아가므로 뷰모델을 만든 뒤에 정한다.
                vm.SelectedLanguage = lang;
                Loc.SetLanguage(lang);
                FillSampleData(vm);

                var popup = new UsagePopup(vm);
                Render(popup, "popup");
                vm.FocusedProvider = UsageProviderKind.Codex;
                Render(popup, "popup-codex");
                vm.FocusedProvider = UsageProviderKind.OpenCode;
                Render(popup, "popup-opencode");
                vm.FocusedProvider = MainViewModel.HmsFocusKey;
                Render(popup, "popup-hms");
                vm.FocusedProvider = UsageProviderKind.Antigravity;
                Render(popup, "popup-antigravity");
                vm.FocusedProvider = UsageProviderKind.Claude;
                // 작업 표시줄 위에 띄우는 접힌 화면(#359) — 공급자마다 한 줄씩, 막대에 시간선.
                // 창 전체를 그린다 — 예전에는 줄이 눌려 보여 MiniUsageContent 만 그렸는데, 렌더 방식(VisualBrush 늘림) 문제였다(#361).
                vm.UsagePanelOpacity = 1.0;
                vm.KeepPopupAboveTaskbar = true;
                Render(popup, "popup-compact");
                vm.KeepPopupAboveTaskbar = false;
                popup.Close();

                var settings = new SettingsWindow(vm);
                settings.Show();
                settings.UpdateLayout();
                var tabs = settings.FindName("SettingsTabs") as System.Windows.Controls.TabControl
                    ?? FindChild<System.Windows.Controls.TabControl>(settings);
                if (tabs is null)
                {
                    Render(settings, "settings");
                }
                else
                {
                    for (var i = 0; i < tabs.Items.Count; i++)
                    {
                        tabs.SelectedIndex = i;
                        var index = i;
                        // 창 그림은 탭 스크롤 영역(창 상한)에서 잘린다 — 트레이 탭 아래쪽 크레딧 체크박스처럼 스크롤해야 보이는
                        // 항목까지 보려고 스크롤 안 내용을 끝까지 한 장 더 그린다(#356). 창이 떠 있는 동안 그린다.
                        Render(settings, $"settings-{i}", afterRender: () =>
                        {
                            if (tabs.Items[index] is System.Windows.Controls.TabItem
                                { Content: System.Windows.Controls.ScrollViewer { Content: FrameworkElement scrolled } })
                                RenderElement(scrolled, $"settings-{index}-full");
                        });
                    }
                }
                settings.Close();

                using (var menu = new TrayMenu(vm, () => { }, () => { }))
                {
                    menu.Strip.Show(-3000, -3000);
                    using var shot = new System.Drawing.Bitmap(menu.Strip.Width, menu.Strip.Height);
                    menu.Strip.DrawToBitmap(shot, new System.Drawing.Rectangle(0, 0, shot.Width, shot.Height));
                    shot.Save(Path.Combine(Environment.GetEnvironmentVariable("CUT_UI_SNAPSHOT_DIR")!, "tray-menu.png"));
                    menu.Strip.Close();
                }

                var connect = new MobileConnectWindow(vm.Mobile);
                Render(connect, "mobile-connect");
                connect.Close();

                // Console 키별 이번 달 비용 창(#382) — 2026-12-10 실측 금액.
                var costs = new ConsoleKeyCostReport(
                [
                    new ConsoleKeyCost("apikey_A", "hermes-a1", 2521m, 702),
                    new ConsoleKeyCost("apikey_B", "kunsarang-local-batch", 202m, 61),
                    new ConsoleKeyCost("apikey_C", "doran", 23m, 40),
                    new ConsoleKeyCost("apikey_D", "badasugi-2", 16m, 21),
                    new ConsoleKeyCost(null, null, 274m, null),
                ], "USD", new DateTimeOffset(2026, 12, 10, 4, 54, 45, TimeSpan.Zero));
                var costWindow = new ConsoleKeyCostWindow(() => Task.FromResult(ConsoleKeyCostResult.Ok(costs)));
                Render(costWindow, "console-key-costs");
                costWindow.Close();

                // 뒤 페이지를 못 읽었을 때와 요청 형식이 바뀌었을 때의 안내(#384).
                var partial = new ConsoleKeyCostWindow(() => Task.FromResult(ConsoleKeyCostResult.Ok(costs with { Incomplete = true })));
                Render(partial, "console-key-costs-partial");
                partial.Close();
                var outdated = new ConsoleKeyCostWindow(() => Task.FromResult(ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsRequestOutdated)));
                Render(outdated, "console-key-costs-outdated");
                outdated.Close();

                // 업데이트 창과 확인 창(#392) — 주·보조 버튼 모양을 함께 본다.
                var update = new UpdateDialog("v9.9.9", "## v9.9.9\n- **bold** item with `code`\n- plain item", onSkip: () => { });
                Render(update, "update-dialog");
                update.Close();
                var message = (Window)Activator.CreateInstance(typeof(DarkMessageBox),
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null,
                    ["Title", "Message text for the snapshot.", "OK", "Cancel"], null)!;
                Render(message, "message-box");
                message.Close();
            }
            finally
            {
                vm.Dispose();
            }
        });
    }

    /// <summary>
    /// 화면 밖에 띄워 레이아웃을 끝낸 뒤 내용물(그림자 여백 포함 루트)을 JPEG 로 저장한다.
    /// 로그로 내보내므로(아티팩트를 받을 수 없는 환경) 크기를 줄이려고 JPEG 를 쓴다.
    /// </summary>
    private static void Render(Window window, string name, string? elementName = null, Action? afterRender = null)
    {
        window.ShowActivated = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -20000;
        window.Top = 0;
        window.Show();
        window.UpdateLayout();
        // 늦게 붙는 바인딩·레이아웃(Loaded 뒤 처리)을 끝내려고 잠깐 디스패처를 돌린다.
        var until = DateTime.UtcNow.AddMilliseconds(400);
        while (DateTime.UtcNow < until) DoEvents();

        // 이름을 주면 그 요소만.
        var root = elementName != null ? window.FindName(elementName) as FrameworkElement : window.Content as FrameworkElement;
        if (root is not null) RenderElement(root, name);
        afterRender?.Invoke();
        window.Hide();
    }

    /// <summary>레이아웃이 끝난 요소 하나를 실제 크기(스크롤 안 내용이면 보이는 영역이 아니라 전체 높이)로 저장한다.</summary>
    private static void RenderElement(FrameworkElement root, string name)
    {
        // 1.5배(144 DPI)로 그려 작은 글씨도 읽히게 한다.
        const double scale = 1.5;
        // 그림은 바깥 여백(창 그림자 자리)만큼 밀려 있다 — ActualWidth 만 쓰면 오른쪽·아래가 그만큼 잘린다.
        var width = Math.Max(1, (int)Math.Ceiling(root.ActualWidth + root.Margin.Left + root.Margin.Right));
        var height = Math.Max(1, (int)Math.Ceiling(root.ActualHeight + root.Margin.Top + root.Margin.Bottom));
        var bitmap = new RenderTargetBitmap((int)(width * scale), (int)(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x30, 0x30, 0x38)), null, new Rect(0, 0, width, height));
            // 요소의 레이아웃 영역만 1:1 로 그린다. 기본 VisualBrush 는 자손 그림 전체의 경계(접힌 화면에서는 숨은 상세 내용·그림자까지)를
            // 사각형에 늘려 맞춰서, 창 전체를 그리면 접힌 화면의 줄이 세로로 눌려 겹쳐 보였다(#361 — 창 높이 문제가 아니라 렌더 방식 문제).
            dc.DrawRectangle(new VisualBrush(root)
            {
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top,
                ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, width, height),
            }, null, new Rect(0, 0, width, height));
        }
        bitmap.Render(visual);
        var encoder = new JpegBitmapEncoder { QualityLevel = 82 };
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(OutputDir!, name + ".jpg"));
        encoder.Save(file);
    }

    private static void DoEvents()
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    private static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;
            if (FindChild<T>(child) is { } nested) return nested;
        }
        return null;
    }

    /// <summary>실제 계정 없이도 화면 구성을 볼 수 있게 대표적인 값을 채운다.</summary>
    private static void FillSampleData(MainViewModel vm)
    {
        var c = vm.ClaudeVm;
        c.HasQuotaData = true;
        c.ShortPercent = 0.42;
        c.LongPercent = 0.18;
        c.ShortTimePercent = 0.55;
        c.HasShortTimeline = true;
        c.ShortPace = GaugePace.From(c.ShortTimePercent, c.ShortPercent, settled: true);
        c.LongTimePercent = 0.6;
        c.HasLongTimeline = true;
        // 7일 차트 — 오늘 막대만 진한 색(#392).
        long[] daily = [40_000, 95_000, 60_000, 0, 130_000, 80_000, 110_000];
        vm.HistoryData = daily
            .Select((tokens, i) => new DailyStats(DateTime.Now.AddDays(i - 6).ToString("yyyy-MM-dd"), tokens, 0, 0, 0, 1))
            .ToList();
        c.LongPace = GaugePace.From(c.LongTimePercent, c.LongPercent, settled: true);
        c.IsActive = true;
        c.ShortSummary = "42% · 2h 13m";
        c.LongSummary = "18% · 3d 4h";
        vm.HideInactiveProviders = false;
        vm.FocusedProvider = UsageProviderKind.Claude;
        vm.TodayInputTokens = 120_000;
        vm.TodayOutputTokens = 34_000;
        vm.TodayCacheRead = 2_500_000;
        vm.TodayCacheWrite = 80_000;
        vm.SessionsLabel = Loc.Sessions(3);
        vm.LastUpdatedLabel = Loc.UpdatedAt("21:44");
        vm.CodexShortWindowLabel = Loc.CodexWindowLabel(300);
        vm.CodexLongWindowLabel = Loc.CodexWindowLabel(10080);
        vm.TodayCostLabel = "$4.21";
        vm.IsCodexActive = true;
        vm.CodexPercent = 0.37;
        vm.CodexLongPercent = 0.6;
        vm.IsCodexLongVisible = true;
        // Codex 는 시간보다 앞선 상태로 둔다 — 초과 색과 문장이 보이게.
        vm.HasCodexShortTimeline = true;
        vm.CodexShortTimePercent = 0.2;
        vm.CodexShortPace = GaugePace.From(0.2, vm.CodexPercent, settled: true);
        vm.HasCodexLongTimeline = true;
        vm.CodexLongTimePercent = 0.71;
        vm.CodexLongPace = GaugePace.From(0.71, vm.CodexLongPercent, settled: true);

        // 크레딧(#351) — Claude 는 켠 적 있지만 지금 꺼진 추가 사용(금액 · 이유), Codex 는 크레딧 잔액.
        var extra = new ExtraUsage
        {
            IsEnabled = false, MonthlyLimit = 2300, UsedCredits = 0, Currency = "USD", DecimalPlaces = 2,
            DisabledReason = "out_of_credits", CreditsEverEnabled = true,
        };
        c.ExtraUsageVisible = ClaudeExtraUsageText.IsVisible(extra);
        c.ExtraCreditsLabel = ClaudeExtraUsageText.Describe(extra);
        c.ExtraUsagePercent = ClaudeExtraUsageText.Percent(extra);
        // Console 프로모션 크레딧(#354) — 2026-11-27 실측과 같은 금액. 시간선(#359)이 보이게 지급·만료를 지금 기준으로 둔다.
        c.ApplyConsoleCredits(ClaudeConsoleReadResult.Ok(
            new ClaudeConsoleCredits(5780, 10000, 2, "USD", DateTimeOffset.Now.AddDays(10), DateTimeOffset.Now.AddDays(-23))));
        vm.CodexVm.ApplyCredits(new CodexCredits(1234.5m, false));

        // 100milionseek(DeepSeek 무료 API) 일일 한도 — OpenCode 와 별도 섹션(#311).
        vm.IsOpenCodeActive = true;
        var now = DateTimeOffset.Now;
        var nextUtcMidnight = new DateTimeOffset(now.UtcDateTime.Date.AddDays(1), TimeSpan.Zero);
        vm.HmsVm.Apply(new HmsReadResult(HmsReadState.Ok,
            new HmsDailyUsage(32_339_025, 400_000_000, 367_660_975, 281, nextUtcMidnight, now.AddDays(1))), now);

        // Antigravity (#345) — 그룹 헤더·포함 모델·미사용 버킷·모델 한정 한도·크레딧 최소 기준.
        vm.IsAntigravityEnabled = true;
        vm.ShowAntigravityThirdPartyQuota = true;
        vm.ShowAbsoluteResetTime = true;
        // 절대 시각 설정을 바꾸면 라벨을 다시 만들므로 그 뒤에 채운다.
        c.ShortReset = UsageCalculator.FormatResetLabel(now.AddHours(2).AddMinutes(14), false, true, now);
        c.LongReset = UsageCalculator.FormatResetLabel(now.AddDays(3).AddHours(4), false, true, now);
        vm.CodexReset = UsageCalculator.FormatResetLabel(now.AddHours(4), false, true, now);
        vm.CodexLongReset = UsageCalculator.FormatResetLabel(now.AddDays(5), false, true, now);
        vm.AntigravityVm.ApplyQuota(
        [
            new AntigravityModelQuota
            {
                ModelId = "gemini-5h", TokenType = "5h", GroupName = "Gemini Models",
                GroupDescription = "Models within this group: Gemini 4 Neon, Gemini 4 Carbon, Gemini 4 Argon, Gemini 4 Hydrogen, Gemini 3.8 Flash",
                RemainingFraction = 0.79, ResetTime = now.AddHours(4).AddMinutes(28),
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
                ModelId = "3p-weekly", TokenType = "weekly", GroupName = "Claude and GPT models",
                GroupDescription = "Models within this group: Claude Opus 5.5, Claude Sonnet 5.5, GPT-OSS 120B",
                RemainingFraction = 1.0, ResetTime = null,
            },
            new AntigravityModelQuota
            {
                ModelId = "gemini-argon-wtu-weekly", TokenType = "weekly", GroupName = "Gemini 4 Argon",
                DisplayName = "Gemini 4 Argon Weekly Limit", RemainingFraction = 0.71, ResetTime = now.AddDays(5).AddHours(10),
            },
        ], "Antigravity", "Google AI Pro", aiCredits: 17, aiCreditsMinimum: 50);
        vm.AntigravityHasData = true;
        vm.AntigravityTierName = vm.AntigravityVm.TierName;
        vm.AntigravityPaidTierName = vm.AntigravityVm.PaidTierName;
        vm.AntigravityAiCreditsText = vm.AntigravityVm.AiCreditsText;
        vm.AntigravityAiCreditsNotice = vm.AntigravityVm.AiCreditsNotice;
        vm.AntigravityModels = vm.AntigravityVm.Models;
        vm.AntigravityPercent = vm.AntigravityVm.Percent;
    }

    private MainViewModel CreateViewModel()
    {
        Directory.CreateDirectory(_dir);
        var settingsService = new SettingsService(Path.Combine(_dir, "claude-usage-tray.json"));
        var credService = new CredentialService(Path.Combine(_dir, ".credentials.json"));
        var apiService = new UsageApiService(credService);
        var notifier = new NotificationService(() => null);
        var weather = new WeatherService();
        var weatherAlert = new WeatherAlertService(
            weather, notifier, () => new NotificationSettings(), Array.Empty<IWeatherWarningProvider>());
        return new MainViewModel(apiService, credService, new SessionMonitor(), new CodexUsageMonitor(),
            new OpenCodeUsageMonitor(), new AntigravityUsageMonitor(), notifier, settingsService, new UpdateService(),
            new HistoryService(_dir), new UsageSyncService(Path.Combine(_dir, "appdata")), weather, weatherAlert,
            claudeAccount: new ClaudeAccountProfileReader(Path.Combine(_dir, ".claude.json")));
    }
}
