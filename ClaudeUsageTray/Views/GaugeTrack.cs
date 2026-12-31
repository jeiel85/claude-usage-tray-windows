using System.Windows;
using System.Windows.Controls;
using Brush = System.Windows.Media.Brush;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 게이지 막대 하나(#403) — 바탕, 사용량, 시간보다 앞선 부분, 시간선 마커를 겹친 틀. 모양은 <c>Views/Controls.xaml</c> 의 기본 스타일이 그린다.
/// 예전에는 막대마다 <c>ProgressBar</c> 두 개와 마커를 창 XAML 에 복사해, 앞선 부분을 경고색으로 그리는 것도 Claude 에만 있었다.
/// 앱의 모든 게이지(큰 게이지·목록 행·크레딧·공급자 목록)는 이 요소를 쓴다.
/// </summary>
public class GaugeTrack : System.Windows.Controls.Control
{
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), 0d, OnUsageChanged);
    public static readonly DependencyProperty TimePercentProperty = Register(nameof(TimePercent), 0d, OnUsageChanged);
    public static readonly DependencyProperty HasTimelineProperty = Register(nameof(HasTimeline), false, OnUsageChanged);
    public static readonly DependencyProperty IsOverProperty = Register(nameof(IsOver), false, OnUsageChanged);
    public static readonly DependencyProperty FillProperty = Register<Brush?>(nameof(Fill), null);
    public static readonly DependencyProperty ThicknessProperty = Register(nameof(Thickness), 4d, OnThicknessChanged);
    public static readonly DependencyProperty GaugeKeyProperty = Register<string?>(nameof(GaugeKey), null, OnGaugeKeyChanged);
    public static readonly DependencyProperty CaptionProperty = Register(nameof(Caption), "");

    private static readonly DependencyPropertyKey WithinTimeKey = DependencyProperty.RegisterReadOnly(
        nameof(WithinTime), typeof(double), typeof(GaugeTrack), new PropertyMetadata(0d));
    public static readonly DependencyProperty WithinTimeProperty = WithinTimeKey.DependencyProperty;

    private static readonly DependencyPropertyKey CornersKey = DependencyProperty.RegisterReadOnly(
        nameof(Corners), typeof(CornerRadius), typeof(GaugeTrack), new PropertyMetadata(new CornerRadius(2)));
    public static readonly DependencyProperty CornersProperty = CornersKey.DependencyProperty;

    private static readonly DependencyPropertyKey FrameHeightKey = DependencyProperty.RegisterReadOnly(
        nameof(FrameHeight), typeof(double), typeof(GaugeTrack), new PropertyMetadata(4d + MarkerOverhang));
    public static readonly DependencyProperty FrameHeightProperty = FrameHeightKey.DependencyProperty;

    private static readonly DependencyPropertyKey WithinKeyKey = DependencyProperty.RegisterReadOnly(
        nameof(WithinKey), typeof(string), typeof(GaugeTrack), new PropertyMetadata(null));
    public static readonly DependencyProperty WithinKeyProperty = WithinKeyKey.DependencyProperty;

    // 시간선 마커가 막대 위아래로 나오는 높이의 합 — 마커가 막대에 묻히지 않는다.
    private const double MarkerOverhang = 4;

    static GaugeTrack()
    {
        // 기본 스타일은 앱 리소스(Controls.xaml)의 암시적 스타일로 준다 — themes/generic.xaml 을 따로 두지 않는다.
        FocusableProperty.OverrideMetadata(typeof(GaugeTrack), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(GaugeTrack), new FrameworkPropertyMetadata(false));
    }

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new GaugePeer(this, () => Caption, () => Value);

    /// <summary>사용 비율(0~1).</summary>
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>창이 지난 비율(0~1) — 시간선 마커의 자리.</summary>
    public double TimePercent { get => (double)GetValue(TimePercentProperty); set => SetValue(TimePercentProperty, value); }

    /// <summary>창 길이를 알아 마커를 그릴 수 있는가.</summary>
    public bool HasTimeline { get => (bool)GetValue(HasTimelineProperty); set => SetValue(HasTimelineProperty, value); }

    /// <summary>시간보다 빠르게 쓰고 있다 — 마커를 앞지른 부분을 경고색으로 그린다.</summary>
    public bool IsOver { get => (bool)GetValue(IsOverProperty); set => SetValue(IsOverProperty, value); }

    /// <summary>서비스 색.</summary>
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>막대 두께(DIP). 틀은 마커가 위아래로 나올 만큼 더 높다.</summary>
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }

    /// <summary>다시 만들어지는 목록 행의 이름(<see cref="GaugeAnimation.KeyProperty"/>).</summary>
    public string? GaugeKey { get => (string?)GetValue(GaugeKeyProperty); set => SetValue(GaugeKeyProperty, value); }

    /// <summary>화면 읽기 프로그램에 주는 막대 이름.</summary>
    public string Caption { get => (string)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }

    /// <summary>서비스 색으로 그릴 비율 — 앞섰으면 마커까지, 아니면 사용량 전부.</summary>
    public double WithinTime => (double)GetValue(WithinTimeProperty);

    /// <summary>막대와 마커를 담는 틀의 높이.</summary>
    public double FrameHeight => (double)GetValue(FrameHeightProperty);

    /// <summary>시간 이내 막대의 이름 — 두 막대의 길이가 달라 <see cref="GaugeKey"/> 를 함께 쓰면 서로의 길이에서 출발한다.</summary>
    public string? WithinKey => (string?)GetValue(WithinKeyProperty);

    /// <summary>막대 끝 둥글기 — 두께의 절반.</summary>
    public CornerRadius Corners => (CornerRadius)GetValue(CornersProperty);

    /// <summary>
    /// Input : 사용 비율, 창이 지난 비율, 앞섰는지와 마커를 그릴 수 있는지
    /// Output: 서비스 색으로 덮을 비율. 시간을 모르거나 앞서지 않았으면 사용 비율 그대로다.
    /// </summary>
    internal static double Within(double value, double timePercent, bool isOver, bool hasTimeline) =>
        isOver && hasTimeline ? Math.Min(value, Math.Clamp(timePercent, 0, 1)) : value;

    private static void OnUsageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var track = (GaugeTrack)d;
        track.SetValue(WithinTimeKey, Within(track.Value, track.TimePercent, track.IsOver, track.HasTimeline));
    }

    private static void OnThicknessChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.SetValue(CornersKey, new CornerRadius((double)e.NewValue / 2));
        d.SetValue(FrameHeightKey, (double)e.NewValue + MarkerOverhang);
    }

    private static void OnGaugeKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.SetValue(WithinKeyKey, e.NewValue is string { Length: > 0 } key ? key + "|within" : null);

    private static DependencyProperty Register<T>(string name, T defaultValue, PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, typeof(T), typeof(GaugeTrack), new PropertyMetadata(defaultValue, changed));
}
