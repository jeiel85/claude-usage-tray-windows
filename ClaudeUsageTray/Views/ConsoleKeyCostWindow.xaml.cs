using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;

namespace ClaudeUsageTray.Views;

/// <summary>한 키의 표시 값 — 금액·비율은 문구로 꾸며 둔다.</summary>
public sealed record ConsoleKeyCostRow(string Name, string Amount, double Share, string ShareText, string Requests);

/// <summary>
/// Console 크레딧 줄을 눌러 여는 창(#382) — 이번 달(UTC 월초~지금) API 키별 비용. 값은 Console 키 목록의 '비용' 칸과 같고
/// 크레딧 차감 내역이 아니다(문구 <see cref="Loc.ConsoleKeyCostsNote"/>).
/// </summary>
public partial class ConsoleKeyCostWindow : Window
{
    internal static readonly Uri CostPageUri = new("https://platform.claude.com/spending/cost");

    private readonly Func<Task<ConsoleKeyCostResult>> _load;
    private bool _closing;

    public ConsoleKeyCostWindow(Func<Task<ConsoleKeyCostResult>> load)
    {
        _load = load;
        InitializeComponent();

        TitleText.Text = Loc.ConsoleKeyCostsTitle;
        PeriodText.Text = Loc.ConsoleKeyCostsPeriod(MonthStartLabel(DateTimeOffset.UtcNow));
        TotalLabel.Text = Loc.ConsoleKeyCostsTotal;
        NoteText.Text = Loc.ConsoleKeyCostsNote;
        OpenConsoleText.Text = Loc.ConsoleKeyCostsOpenConsole;

        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) CloseOnce();
        };
        Closing += (_, _) => _closing = true;
        Loaded += async (_, _) =>
        {
            await LoadAsync();
            // 팝업처럼 다른 곳을 누르면 닫는다. 읽는 동안에는 걸지 않는다 — 처음 읽을 때 Console 용 숨은 WebView2 창이
            // 만들어지며 잠깐 활성화를 가져간다.
            if (_closing) return;
            Deactivated += (_, _) => CloseOnce();
            if (!IsActive) Activate();
        };
    }

    /// <summary>창을 팝업 왼쪽에 붙여 연다(자리가 없으면 팝업 위 가운데). 닫힐 때까지 기다린다.</summary>
    public static void ShowNextTo(Window owner, Func<Task<ConsoleKeyCostResult>> load)
    {
        var window = new ConsoleKeyCostWindow(load) { Owner = owner };
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = owner.Left - window.Width + 6 >= SystemParameters.VirtualScreenLeft
            ? owner.Left - window.Width + 6
            : owner.Left + Math.Max(0, (owner.ActualWidth - window.Width) / 2);
        window.Top = owner.Top;
        window.ShowDialog();
    }

    internal async Task LoadAsync()
    {
        SetStatus(Loc.ConsoleKeyCostsLoading);
        ConsoleKeyCostResult result;
        try
        {
            result = await _load();
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Console key cost window could not load: {ex.Message}");
            result = ConsoleKeyCostResult.Failed(Loc.ConsoleKeyCostsReadFailed(ex.GetType().Name));
        }
        if (_closing) return;
        Apply(result);
    }

    internal void Apply(ConsoleKeyCostResult result)
    {
        if (result is not { State: ClaudeConsoleSessionState.Ok, Report: { } report })
        {
            KeyRows.ItemsSource = null;
            TotalRow.Visibility = Visibility.Collapsed;
            UpdatedText.Text = "";
            SetStatus(result.State switch
            {
                ClaudeConsoleSessionState.SignedOut => Loc.ConsoleCreditsSignedOut,
                ClaudeConsoleSessionState.NotConnected => Loc.ConsoleNotConnected,
                _ => result.Error ?? Loc.ConsoleKeyCostsReadFailed("unknown"),
            });
            return;
        }

        var rows = BuildRows(report);
        KeyRows.ItemsSource = rows;
        SetStatus(rows.Count == 0 ? Loc.ConsoleKeyCostsEmpty : null);
        TotalRow.Visibility = Visibility.Visible;
        TotalText.Text = Money(report.TotalMinor, report.Currency);
        UpdatedText.Text = report.RefreshedAt is { } at
            ? Loc.ConsoleKeyCostsUpdated(at.ToLocalTime().ToString("MM-dd HH:mm", CultureInfo.InvariantCulture))
            : "";
    }

    private void SetStatus(string? status)
    {
        StatusText.Text = status ?? "";
        StatusText.Visibility = string.IsNullOrEmpty(status) ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>키마다 금액·전체 대비 비율·요청 수 문구. 막대는 이번 달 합계 대비 비율.</summary>
    internal static IReadOnlyList<ConsoleKeyCostRow> BuildRows(ConsoleKeyCostReport report)
    {
        var total = report.TotalMinor;
        return report.Keys.Select(key =>
        {
            var share = total > 0 ? (double)Math.Clamp(key.AmountMinor / total, 0m, 1m) : 0;
            return new ConsoleKeyCostRow(
                key.KeyId == null ? Loc.ConsoleKeyCostsUnassigned : string.IsNullOrWhiteSpace(key.Name) ? key.KeyId : key.Name!,
                Money(key.AmountMinor, report.Currency),
                share,
                share.ToString("P0", CultureInfo.InvariantCulture).Replace(" ", ""),
                key.Requests is { } requests ? Loc.ConsoleKeyCostsRequests(requests) : "");
        }).ToList();
    }

    internal static string Money(decimal minor, string currency) =>
        ClaudeExtraUsageText.FormatMoney((double)minor, currency, 2);

    internal static string MonthStartLabel(DateTimeOffset nowUtc)
    {
        var utc = nowUtc.ToUniversalTime();
        return new DateTime(utc.Year, utc.Month, 1).ToString("MM-dd", CultureInfo.InvariantCulture);
    }

    private void CloseOnce()
    {
        if (_closing) return;
        _closing = true;
        Close();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => CloseOnce();

    private void OpenConsoleBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(CostPageUri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Console cost page could not be opened: {ex.Message}");
        }
        CloseOnce();
    }
}
