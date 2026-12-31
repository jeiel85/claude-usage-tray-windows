using System.Windows;
using System.Windows.Controls;
using ClaudeUsageTray.Services;
using Brush = System.Windows.Media.Brush;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 한도 하나를 그리는 줄(#403) — 이름 · 초기화 · 퍼센트와 <see cref="GaugeTrack"/>, 그 아래 페이스 문장. 세 모양이 있다(<c>Views/Controls.xaml</c>):
/// <list type="bullet">
/// <item><see cref="IsLead"/>: 공급자 화면 맨 위의 큰 게이지 — 큰 숫자, 굵은 막대, 페이스 문장.</item>
/// <item>기본: 이름을 자르지 않는 줄. 폭이 모자라면 초기화 문구만 오른쪽 정렬로 줄바꿈한다(#234).</item>
/// <item><see cref="TrimLabel"/>: 이름이 길 수 있는 목록 줄 — 이름만 말줄임하고 전체 이름을 툴팁에 둔다.</item>
/// </list>
/// 화면 규칙은 <c>docs/UI_GUIDELINES.md</c> 3절.
/// </summary>
public class QuotaGauge : System.Windows.Controls.Control
{
    public static readonly DependencyProperty LabelProperty = Register(nameof(Label), "");
    public static readonly DependencyProperty LabelTipProperty = Register<string?>(nameof(LabelTip), null);
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), 0d, OnPercentChanged);
    public static readonly DependencyProperty PercentTextProperty = Register<string?>(nameof(PercentText), null, OnPercentChanged);
    public static readonly DependencyProperty TimePercentProperty = Register(nameof(TimePercent), 0d);
    public static readonly DependencyProperty HasTimelineProperty = Register(nameof(HasTimeline), false);
    public static readonly DependencyProperty PaceProperty = Register(nameof(Pace), GaugePace.Unknown);
    public static readonly DependencyProperty ResetProperty = Register(nameof(Reset), "", OnResetChanged);
    public static readonly DependencyProperty WarningProperty = Register(nameof(Warning), "", OnWarningChanged);
    public static readonly DependencyProperty NoteProperty = Register(nameof(Note), "");
    public static readonly DependencyProperty FillProperty = Register<Brush?>(nameof(Fill), null);
    public static readonly DependencyProperty GaugeKeyProperty = Register<string?>(nameof(GaugeKey), null);
    public static readonly DependencyProperty IsLeadProperty = Register(nameof(IsLead), false);
    public static readonly DependencyProperty TrimLabelProperty = Register(nameof(TrimLabel), false);

    private static readonly DependencyPropertyKey DisplayPercentKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayPercent), typeof(string), typeof(QuotaGauge), new PropertyMetadata(0d.ToString("P0")));
    public static readonly DependencyProperty DisplayPercentProperty = DisplayPercentKey.DependencyProperty;

    private static readonly DependencyPropertyKey ResetTextKey = DependencyProperty.RegisterReadOnly(
        nameof(ResetText), typeof(string), typeof(QuotaGauge), new PropertyMetadata(""));
    public static readonly DependencyProperty ResetTextProperty = ResetTextKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasWarningKey = DependencyProperty.RegisterReadOnly(
        nameof(HasWarning), typeof(bool), typeof(QuotaGauge), new PropertyMetadata(false));
    public static readonly DependencyProperty HasWarningProperty = HasWarningKey.DependencyProperty;

    static QuotaGauge()
    {
        FocusableProperty.OverrideMetadata(typeof(QuotaGauge), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(QuotaGauge), new FrameworkPropertyMetadata(false));
    }

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>이름 툴팁 — "42% 사용 · 잔량 58%".</summary>
    public string? LabelTip { get => (string?)GetValue(LabelTipProperty); set => SetValue(LabelTipProperty, value); }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>퍼센트 자리의 글자. null 이면 <see cref="Value"/> 를 퍼센트로 적는다 — 아직 모르는 값("—")에만 준다.</summary>
    public string? PercentText { get => (string?)GetValue(PercentTextProperty); set => SetValue(PercentTextProperty, value); }
    public double TimePercent { get => (double)GetValue(TimePercentProperty); set => SetValue(TimePercentProperty, value); }
    public bool HasTimeline { get => (bool)GetValue(HasTimelineProperty); set => SetValue(HasTimelineProperty, value); }
    public GaugePace Pace { get => (GaugePace)GetValue(PaceProperty); set => SetValue(PaceProperty, value); }
    /// <summary>초기화 라벨(<see cref="UsageCalculator.FormatResetLabel"/>). 앞의 " · " 는 떼고 그린다.</summary>
    public string Reset { get => (string)GetValue(ResetProperty); set => SetValue(ResetProperty, value); }
    /// <summary>경고 문장(조기 소진 예상). 있으면 페이스 문장 대신 보인다 — 같은 말을 두 번 하지 않는다.</summary>
    public string Warning { get => (string)GetValue(WarningProperty); set => SetValue(WarningProperty, value); }
    /// <summary>막대 아래 보조 줄(토큰 수·사용/잔량 요약).</summary>
    public string Note { get => (string)GetValue(NoteProperty); set => SetValue(NoteProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public string? GaugeKey { get => (string?)GetValue(GaugeKeyProperty); set => SetValue(GaugeKeyProperty, value); }
    public bool IsLead { get => (bool)GetValue(IsLeadProperty); set => SetValue(IsLeadProperty, value); }
    public bool TrimLabel { get => (bool)GetValue(TrimLabelProperty); set => SetValue(TrimLabelProperty, value); }

    public string DisplayPercent => (string)GetValue(DisplayPercentProperty);
    public string ResetText => (string)GetValue(ResetTextProperty);
    public bool HasWarning => (bool)GetValue(HasWarningProperty);

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new GaugePeer(this, () => GaugePeer.Join(Label, DisplayPercent, ResetText, HasWarning ? Warning : Pace.Text, Note), () => Value);

    /// <summary>초기화 라벨은 앞 값에 이어 붙이던 " · 2h 13m 후 초기화" 꼴이다 — 혼자 놓이는 자리에서는 구분점을 뗀다.</summary>
    internal static string TrimSeparator(string? label) => (label ?? "").TrimStart(' ', '·');

    private static void OnPercentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gauge = (QuotaGauge)d;
        gauge.SetValue(DisplayPercentKey, gauge.PercentText ?? gauge.Value.ToString("P0"));
    }

    private static void OnResetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.SetValue(ResetTextKey, TrimSeparator((string?)e.NewValue));

    private static void OnWarningChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.SetValue(HasWarningKey, !string.IsNullOrEmpty((string?)e.NewValue));

    private static DependencyProperty Register<T>(string name, T defaultValue, PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, typeof(T), typeof(QuotaGauge), new PropertyMetadata(defaultValue, changed));
}
