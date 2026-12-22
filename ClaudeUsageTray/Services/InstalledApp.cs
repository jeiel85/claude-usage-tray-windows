using System.IO;
using ClaudeUsageTray.Services.Mobile;
using Microsoft.Win32;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 설치 파일(<c>installer/ClaudeUsageTray.iss</c>, #390)로 설치된 앱인지와, 설치 뒤 앱이 맡는 뒷정리.
/// 업데이트는 설치 파일이 아니라 <see cref="UpdateService"/> 가 exe 만 바꾸므로(<c>docs/DECISIONS.md</c> D-7) 앱 목록의 버전은 앱이 맞춘다.
/// </summary>
internal static class InstalledApp
{
    /// <summary>Inno Setup 이 만드는 제거 정보 키. GUID 는 설치 스크립트의 AppId 와 같아야 한다(<c>InstalledAppTests</c>).</summary>
    internal const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{E030BCE7-1564-4EE2-AF66-88E30C366531}_is1";

    /// <summary>지금 실행 중인 exe 가 설치 파일로 설치한 폴더의 것인가. 설치본이 있어도 다른 폴더의 포터블을 실행 중이면 false.</summary>
    public static bool IsInstalled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(UninstallKey);
        return IsInstalledAt(key?.GetValue("InstallLocation") as string, Environment.ProcessPath);
    }

    internal static bool IsInstalledAt(string? installLocation, string? exePath)
    {
        if (string.IsNullOrWhiteSpace(installLocation) || string.IsNullOrWhiteSpace(exePath)) return false;
        return string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(installLocation)),
            Path.GetDirectoryName(Path.GetFullPath(exePath)),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Input : 설정 저장소, 알림 표시 함수(제목, 본문)
    /// Output: 없음
    /// 핵심 로직: 앱 목록의 버전을 지금 버전으로 맞추고, 이 위치에서 처음 실행될 때 한 번 방화벽 규칙이 옛 exe 를 가리키는지 본다.
    ///           규칙은 exe 경로로 한정돼 있어 포터블에서 옮겨 오면 휴대폰이 조용히 연결되지 않는다. 고치려면 관리자 승인이 필요해
    ///           앱이 대신 바꾸지 않고 알리기만 한다. netsh 를 띄우므로 UI 스레드에서 부르지 않는다.
    /// </summary>
    public static void AfterStart(SettingsService settings, Action<string, string> notify)
    {
        if (Environment.ProcessPath is not { } exe || !IsInstalled()) return;
        SyncDisplayVersion();

        var firstRunHere = settings.Update(s =>
        {
            if (string.Equals(s.FirewallCheckedExe, exe, StringComparison.OrdinalIgnoreCase)) return null;
            s.FirewallCheckedExe = exe;
            return s;
        });
        if (firstRunHere is { MobileEnabled: true } && MobileFirewall.PointsToAnotherExe(exe))
            notify(Loc.FirewallMovedTitle, Loc.FirewallMovedBody);
    }

    private static void SyncDisplayVersion()
    {
        try
        {
            var version = UpdateService.CurrentVersion.ToString(3);
            using var key = Registry.CurrentUser.OpenSubKey(UninstallKey, writable: true);
            if (key is not null && key.GetValue("DisplayVersion") as string != version) key.SetValue("DisplayVersion", version);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            DiagnosticLog.Write($"install: could not update the version in the app list ({ex.GetType().Name})");
        }
    }
}
