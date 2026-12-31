using System.Windows;
using Brush = System.Windows.Media.Brush;

namespace ClaudeUsageTray.Views;

/// <summary>서비스 표식 칸(#403) — 두 글자(<c>Cl</c>·<c>Cx</c>·<c>Oc</c>·<c>Ds</c>·<c>Ag</c>)와 서비스 색. 모양은 <c>Views/Controls.xaml</c>.</summary>
public class ServiceMark : System.Windows.Controls.Control
{
    public static readonly DependencyProperty MarkProperty =
        DependencyProperty.Register(nameof(Mark), typeof(string), typeof(ServiceMark), new PropertyMetadata(""));
    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(ServiceMark), new PropertyMetadata(null));
    public static readonly DependencyProperty TintProperty =
        DependencyProperty.Register(nameof(Tint), typeof(Brush), typeof(ServiceMark), new PropertyMetadata(null));

    static ServiceMark()
    {
        FocusableProperty.OverrideMetadata(typeof(ServiceMark), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(ServiceMark), new FrameworkPropertyMetadata(false));
    }

    public string Mark { get => (string)GetValue(MarkProperty); set => SetValue(MarkProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush? Tint { get => (Brush?)GetValue(TintProperty); set => SetValue(TintProperty, value); }
}
