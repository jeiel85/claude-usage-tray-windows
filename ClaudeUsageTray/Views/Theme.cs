using Brush = System.Windows.Media.Brush;

namespace ClaudeUsageTray.Views;

/// <summary>
/// 코드에서 그리는 요소(차트·시간선·상태 점)가 <c>Views/Theme.xaml</c> 의 색을 읽는 통로(<c>DESIGN.md</c>).
/// 색을 코드에 다시 적지 않게 한다.
/// </summary>
internal static class Theme
{
    /// <summary>
    /// Input : Theme.xaml 의 브러시 키
    /// Output: 그 브러시. 없는 키면 <see cref="System.Windows.ResourceReferenceKeyNotFoundException"/>
    /// </summary>
    public static Brush Brush(string key) => (Brush)System.Windows.Application.Current.FindResource(key);
}
