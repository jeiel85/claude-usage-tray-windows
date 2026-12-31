using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 게이지를 화면 읽기 프로그램에 알리는 부분(#403). 템플릿 안의 글자는 접근성 트리의 컨트롤 보기에서 빠지므로,
/// 부품이 직접 "이름, 퍼센트, 초기화, 페이스" 를 한 번에 말한다. 겹쳐 그린 막대 두 개는 값이 둘로 읽히지 않게 자식으로 내놓지 않는다.
/// </summary>
internal sealed class GaugePeer(FrameworkElement owner, Func<string> name, Func<double> value)
    : FrameworkElementAutomationPeer(owner), IRangeValueProvider
{
    public override object? GetPattern(PatternInterface pattern) =>
        pattern == PatternInterface.RangeValue ? this : base.GetPattern(pattern);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
    protected override string GetClassNameCore() => Owner.GetType().Name;
    protected override string GetNameCore() => name();
    protected override List<AutomationPeer>? GetChildrenCore() => null;

    public bool IsReadOnly => true;
    public double Minimum => 0;
    public double Maximum => 1;
    public double SmallChange => double.NaN;
    public double LargeChange => double.NaN;
    public double Value => Math.Clamp(value(), 0, 1);
    public void SetValue(double newValue) => throw new InvalidOperationException();

    /// <summary>빈 조각은 빼고 쉼표로 잇는다.</summary>
    internal static string Join(params string?[] parts) => string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
}

/// <summary>공급자 목록 줄 — 누를 수 있는 단추이고, 줄에 보이는 값을 이름으로 말한다.</summary>
internal sealed class ProviderRowPeer(ProviderRow owner) : ButtonAutomationPeer(owner)
{
    protected override string GetNameCore()
    {
        var row = (ProviderRow)Owner;
        return GaugePeer.Join(row.Title, row.DisplayPercent, row.CaptionText);
    }

    protected override List<AutomationPeer>? GetChildrenCore() => null;
}
