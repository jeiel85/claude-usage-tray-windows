using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 트레이 우클릭 메뉴(#403) — 공급자별 지금 값(읽기 전용)과 새로고침·설정·종료. 어두운 모양이고 문구는 앱 언어를 따른다.
/// 문구는 메뉴를 열 때와 열려 있는 동안 1초마다 다시 만든다 — 닫혀 있을 때는 아무 일도 하지 않는다.
/// </summary>
internal sealed class TrayMenu : IDisposable
{
    /// <summary>메뉴의 상태 한 줄. ColorKey 는 앞에 찍는 점의 색 토큰.</summary>
    internal readonly record struct StatusLine(string ColorKey, string Text);

    private readonly MainViewModel _vm;
    private readonly List<ToolStripMenuItem> _status = [];
    private readonly ToolStripMenuItem _next = new() { Enabled = false };
    private readonly ToolStripMenuItem _refresh;
    private readonly ToolStripMenuItem _settings;
    private readonly ToolStripMenuItem _quit;
    private readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };

    public ContextMenuStrip Strip { get; }

    public TrayMenu(MainViewModel vm, Action openSettings, Action quit)
    {
        _vm = vm;
        Strip = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            BackColor = Theme.DrawingColor("CardBrush"),
            ForeColor = Theme.DrawingColor("TextPrimary"),
            Font = new Font("Segoe UI", 9f),
            Padding = new Padding(4, 6, 4, 6),
        };

        foreach (var line in StatusLines(vm))
        {
            var item = new ToolStripMenuItem { Enabled = false, Tag = line.ColorKey };
            _status.Add(item);
            Strip.Items.Add(item);
        }
        Strip.Items.Add(new ToolStripSeparator());
        Strip.Items.Add(_next);
        _refresh = Add(async () => await _vm.RefreshNowAsync());
        Strip.Items.Add(new ToolStripSeparator());
        _settings = Add(openSettings);
        _quit = Add(quit);
        foreach (ToolStripItem item in Strip.Items)
            if (item is ToolStripMenuItem) item.Padding = new Padding(0, 4, 0, 4);

        UpdateText();
        Strip.HandleCreated += (_, _) => RoundCorners(Strip.Handle);
        Strip.Opening += (_, _) => UpdateText();
        Strip.Opened += (_, _) => _tick.Start();
        Strip.Closed += (_, _) => _tick.Stop();
        _tick.Tick += (_, _) => UpdateText();
    }

    private ToolStripMenuItem Add(Action onClick)
    {
        var item = new ToolStripMenuItem();
        item.Click += (_, _) => onClick();
        Strip.Items.Add(item);
        return item;
    }

    internal void UpdateText()
    {
        var lines = StatusLines(_vm);
        for (var i = 0; i < _status.Count; i++) _status[i].Text = lines[i].Text;
        _next.Text = Loc.TrayNextRefresh(_vm.NextRefreshLabel is { Length: > 0 } left ? left : "—");
        _refresh.Text = Loc.Refresh;
        _settings.Text = Loc.Settings;
        _quit.Text = Loc.Quit;
    }

    /// <summary>
    /// Input : 메인 뷰모델
    /// Output: 공급자마다 한 줄 — 순서와 개수는 늘 같다. 값을 못 받은 공급자는 0% 대신 "데이터 없음"·"—" 로 적는다.
    /// </summary>
    internal static IReadOnlyList<StatusLine> StatusLines(MainViewModel vm)
    {
        var loading = vm.IsLoading && vm.ClaudeVm.ShortPercent == 0 && vm.CodexPercent == 0;
        string Or(bool hasError, Func<string> value) => loading ? Loc.LoadingShort : hasError ? Loc.Unavailable : value();

        return
        [
            new("ClaudeBrush", "Claude  " + Or(vm.ClaudeVm.HasError,
                () => Loc.TrayClaudeUsage(Percent(vm.ClaudeVm.ShortPercent), Percent(vm.ClaudeVm.LongPercent)))),
            new("CodexBrush", "Codex  " + Or(vm.CodexHasError, () => Percent(vm.CodexPercent))),
            new("OpenCodeBrush", "OpenCode  " + Or(vm.OpenCodeHasError,
                () => vm.OpenCodeRequestCountLabel is null or "" or "—"
                    ? "—"
                    : Loc.TrayOpenCodeUsage(vm.OpenCodeRequestCountLabel, vm.OpenCodeInputLabel, vm.OpenCodeOutputLabel))),
            // 할당량을 못 받았으면 0% 대신 "—"
            new("AntigravityBrush", "Antigravity  " + Or(vm.AntigravityHasError && !vm.AntigravityHasData,
                () => vm.AntigravityHasData ? Percent(vm.AntigravityPercent) : "—")),
        ];
    }

    private static string Percent(double value) => $"{Math.Round(value * 100):0}%";

    public void Dispose()
    {
        _tick.Dispose();
        Strip.Font.Dispose();
        Strip.Dispose();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Windows 11 은 창 모서리를 둥글게 깎아 준다. 그 이전 버전은 이 속성을 모르고 네모로 둔다.</summary>
    private static void RoundCorners(IntPtr handle)
    {
        const int windowCornerPreference = 33;
        var roundSmall = 3;
        _ = DwmSetWindowAttribute(handle, windowCornerPreference, ref roundSmall, sizeof(int));
    }

    /// <summary>Theme.xaml 토큰으로 그리는 메뉴. WinForms 기본 모양은 흰 바탕이라 앱과 따로 논다.</summary>
    private sealed class DarkMenuRenderer : ToolStripRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(Theme.DrawingColor("CardBrush"));
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(Theme.DrawingColor("LineStrongBrush"));
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (e.Item is { Selected: true, Enabled: true })
            {
                using var hover = new SolidBrush(Theme.DrawingColor("RaisedBrush"));
                using var path = RoundedRect(new RectangleF(3, 1, e.Item.Width - 7, e.Item.Height - 2), 5);
                g.FillPath(hover, path);
            }
            if (e.Item.Tag is string colorKey)
            {
                var dot = Math.Max(6f, e.Item.Height * 0.27f);
                using var brush = new SolidBrush(Theme.DrawingColor(colorKey));
                g.FillEllipse(brush, (e.Item.ContentRectangle.Left + e.Item.Height * 0.55f) - dot / 2, (e.Item.Height - dot) / 2, dot, dot);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            // 상태 줄은 누를 수 없을 뿐 읽는 값이다 — 기본의 회색 음각 대신 본문색으로 그린다.
            var color = Theme.DrawingColor(e.Item.Enabled ? "TextPrimary" : e.Item.Tag is string ? "TextBody" : "TextSecondary");
            var row = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, row, color, e.TextFormat | TextFormatFlags.VerticalCenter);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Pen(Theme.DrawingColor("LineBrush"));
            var y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, 0, y, e.Item.Width, y);
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            var d = radius * 2;
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
