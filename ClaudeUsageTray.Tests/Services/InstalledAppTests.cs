using System.IO;
using System.Runtime.CompilerServices;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Services.Mobile;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

// 설치 파일(#390)과 앱이 서로 맞아야 하는 값들. 설치·이전·제거 자체는 tools/test-installer.ps1 이 CI 러너에서 확인한다.
public class InstalledAppTests
{
    [Theory]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\ClaudeUsageTray\", @"C:\Users\me\AppData\Local\Programs\ClaudeUsageTray\ClaudeUsageTray.exe", true)]
    [InlineData(@"c:\users\ME\appdata\local\programs\claudeusagetray", @"C:\Users\me\AppData\Local\Programs\ClaudeUsageTray\ClaudeUsageTray.exe", true)]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\ClaudeUsageTray\", @"D:\Util\ClaudeUsageTray\ClaudeUsageTray.exe", false)]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\", @"C:\Users\me\AppData\Local\Programs\ClaudeUsageTray\ClaudeUsageTray.exe", false)]
    [InlineData(null, @"D:\Util\ClaudeUsageTray.exe", false)]
    public void IsInstalledAt_OnlyForTheExeInTheInstallFolder(string? location, string exe, bool expected) =>
        Assert.Equal(expected, InstalledApp.IsInstalledAt(location, exe));

    [Theory]
    [InlineData(null, false)]                                                       // 규칙 없음
    [InlineData(@"Program: C:\new\ClaudeUsageTray.exe", false)]                      // 지금 exe
    [InlineData(@"Program: D:\Util\ClaudeUsageTray\ClaudeUsageTray.exe", true)]      // 옛 위치
    public void FirewallRule_PointsToAnotherExe(string? netshOutput, bool expected) =>
        Assert.Equal(expected, MobileFirewall.IsForAnotherExe(netshOutput, @"c:\New\ClaudeUsageTray.exe"));

    [Fact]
    public void InstallerScript_MatchesTheApp()
    {
        var script = File.ReadAllText(Path.Combine(RepoRoot(), "installer", "ClaudeUsageTray.iss"));
        var app = File.ReadAllText(Path.Combine(RepoRoot(), "ClaudeUsageTray", "App.xaml.cs"));

        var guid = InstalledApp.UninstallKey[(InstalledApp.UninstallKey.LastIndexOf('\\') + 1)..^"_is1".Length];
        Assert.Contains($"AppId={{{guid}", script);
        const string mutex = "ClaudeUsageTray_SingleInstance_v1";
        Assert.Contains($"\"{mutex}\"", app);
        Assert.Contains($"AppMutex={mutex}", script);
        Assert.Contains($"'{MobileFirewall.LanRuleName}'", script);
        Assert.Contains($"'{MobileFirewall.TailscaleRuleName}'", script);
        // V3 가 PowerShell 실행을 막는 PC 가 있다(#386) — 설치 과정은 PowerShell 에 기대지 않는다.
        Assert.DoesNotContain("powershell.exe", script, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot([CallerFilePath] string path = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
