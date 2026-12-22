using Microsoft.Web.WebView2.Core;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 앱 전용 로그인 WebView2(Console·OpenCode)에서 로그인에 필요 없는 기능을 막는다. 이 창은 주소 표시줄이 없고 사용자는 앱 화면으로
/// 여기므로, 열린 사이트(또는 그 안의 광고·탈취된 스크립트)가 파일을 내려받게 하거나 다른 프로그램을 띄우거나 평문 페이지로
/// 보내는 길을 남기지 않는다. 로그인 공급자(Google·GitHub 등)의 https 이동과 팝업은 그대로 둔다.
/// </summary>
internal static class WebViewHardening
{
    public static void Apply(CoreWebView2 core)
    {
        core.Settings.AreHostObjectsAllowed = false;
        core.NavigationStarting += (_, e) => e.Cancel |= !IsAllowedPage(e.Uri);
        core.NewWindowRequested += (_, e) => e.Handled |= !IsAllowedPage(e.Uri);
        core.DownloadStarting += (_, e) => e.Cancel = true;
        core.LaunchingExternalUriScheme += (_, e) => e.Cancel = true;
        core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
    }

    /// <summary>로그인 창에 열어도 되는 주소 — https 와, 로그인 팝업이 처음 여는 빈 문서(about:blank)뿐.</summary>
    internal static bool IsAllowedPage(string? uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var parsed)
        && (parsed.Scheme == Uri.UriSchemeHttps || parsed.AbsoluteUri == "about:blank");
}
