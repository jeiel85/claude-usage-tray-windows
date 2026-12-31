using System.Windows;
using Brush = System.Windows.Media.Brush;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 공급자 목록의 한 줄(#403) — 표식 · 이름 · 남은 시간 · 게이지 · 퍼센트. 누르면 그 공급자를 위쪽에 펼친다.
/// 팝업의 목록과 "작업 표시줄 위 고정" 화면이 같은 줄을 쓴다. 고정 화면에서는 <c>IsHitTestVisible=False</c> 로 둬 창을 끌 수 있게 한다.
/// </summary>
public class ProviderRow : System.Windows.Controls.Button
{
    public static readonly DependencyProperty MarkProperty = Register(nameof(Mark), "");
    public static readonly DependencyProperty TitleProperty = Register(nameof(Title), "");
    public static readonly DependencyProperty CaptionProperty = Register(nameof(Caption), "", OnCaptionChanged);
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), 0d, OnPercentChanged);
    public static readonly DependencyProperty PercentTextProperty = Register<string?>(nameof(PercentText), null, OnPercentChanged);
    public static readonly DependencyProperty TimePercentProperty = Register(nameof(TimePercent), 0d);
    public static readonly DependencyProperty HasTimelineProperty = Register(nameof(HasTimeline), false);
    public static readonly DependencyProperty IsOverProperty = Register(nameof(IsOver), false);
    public static readonly DependencyProperty HasGaugeProperty = Register(nameof(HasGauge), true);
    public static readonly DependencyProperty FillProperty = Register<Brush?>(nameof(Fill), null);
    public static readonly DependencyProperty TintProperty = Register<Brush?>(nameof(Tint), null);
    public static readonly DependencyProperty IsSelectedProperty = Register(nameof(IsSelected), false);

    private static readonly DependencyPropertyKey DisplayPercentKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayPercent), typeof(string), typeof(ProviderRow), new PropertyMetadata(0d.ToString("P0")));
    public static readonly DependencyProperty DisplayPercentProperty = DisplayPercentKey.DependencyProperty;

    private static readonly DependencyPropertyKey CaptionTextKey = DependencyProperty.RegisterReadOnly(
        nameof(CaptionText), typeof(string), typeof(ProviderRow), new PropertyMetadata(""));
    public static readonly DependencyProperty CaptionTextProperty = CaptionTextKey.DependencyProperty;

    /// <summary>표식 두 글자("Cl"·"Cx"…) — C 하나로는 Claude 와 Codex 가 구분되지 않는다.</summary>
    public string Mark { get => (string)GetValue(MarkProperty); set => SetValue(MarkProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>이름 오른쪽 보조 문구 — 초기화까지 남은 시간이나 상태.</summary>
    public string Caption { get => (string)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>오른쪽 숫자. null 이면 <see cref="Value"/> 를 퍼센트로 적는다.</summary>
    public string? PercentText { get => (string?)GetValue(PercentTextProperty); set => SetValue(PercentTextProperty, value); }
    public double TimePercent { get => (double)GetValue(TimePercentProperty); set => SetValue(TimePercentProperty, value); }
    public bool HasTimeline { get => (bool)GetValue(HasTimelineProperty); set => SetValue(HasTimelineProperty, value); }
    public bool IsOver { get => (bool)GetValue(IsOverProperty); set => SetValue(IsOverProperty, value); }
    /// <summary>한도를 아는가 — 모르면 게이지 자리를 비운다(빈 막대는 0% 로 읽힌다).</summary>
    public bool HasGauge { get => (bool)GetValue(HasGaugeProperty); set => SetValue(HasGaugeProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    /// <summary>표식 바탕 — 서비스 색을 옅게 깐 것.</summary>
    public Brush? Tint { get => (Brush?)GetValue(TintProperty); set => SetValue(TintProperty, value); }
    /// <summary>위쪽에 펼쳐져 있는 공급자인가.</summary>
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }

    public string DisplayPercent => (string)GetValue(DisplayPercentProperty);
    public string CaptionText => (string)GetValue(CaptionTextProperty);

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ProviderRowPeer(this);

    /// <summary>
    /// Input : 초기화 라벨 " · 2h 13m 후 초기화 (01-02 09:00)"
    /// Output: 목록에 넣을 짧은 말 "2h 13m 후 초기화" — 절대 시각은 펼친 화면에 있다
    /// </summary>
    internal static string ShortCaption(string? label)
    {
        var text = QuotaGauge.TrimSeparator(label);
        var paren = text.IndexOf(" (", StringComparison.Ordinal);
        return paren > 0 ? text[..paren] : text;
    }

    private static void OnPercentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var row = (ProviderRow)d;
        row.SetValue(DisplayPercentKey, row.PercentText ?? row.Value.ToString("P0"));
    }

    private static void OnCaptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.SetValue(CaptionTextKey, ShortCaption((string?)e.NewValue));

    private static DependencyProperty Register<T>(string name, T defaultValue, PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, typeof(T), typeof(ProviderRow), new PropertyMetadata(defaultValue, changed));
}
