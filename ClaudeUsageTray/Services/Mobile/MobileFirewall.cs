using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ClaudeUsageTray.Services.Mobile;

/// <summary>
/// 휴대폰 API 의 인바운드 방화벽 규칙(Homebase <c>MobileFirewall</c>, DECISIONS M-14·M-15).
/// 두 규칙 모두 이 exe·TCP 포트로만 한정한다.
/// <list type="bullet">
/// <item><see cref="LanRuleName"/>: 원격 LocalSubnet, <b>개인(Private) 프로필만</b> — 카페·공항 Wi-Fi(공용)에는 열리지 않는다.</item>
/// <item><see cref="TailscaleRuleName"/>: 원격 100.64.0.0/10, 모든 프로필(WireGuard 터널 안이므로).</item>
/// </list>
///
/// 왜 트레이가 직접 하나: Homebase 는 LocalSystem 서비스(Agent)가 규칙을 관리하지만 이 앱은 사용자 권한 트레이 하나뿐이다.
/// 규칙이 없으면 Windows 가 처음 수신할 때 "액세스 허용" 대화상자를 띄우는데, 거기서 허용하면 범위 제한 없이 이 exe 의
/// 모든 포트가 열리고 취소하면 차단 규칙이 남는다. 그래서 사용자가 버튼을 한 번 눌러(UAC) 좁은 규칙을 직접 넣게 한다.
/// </summary>
public static class MobileFirewall
{
    public const string LanRuleName = "Claude Usage Tray Mobile (LAN)";
    public const string TailscaleRuleName = "Claude Usage Tray Mobile (Tailscale)";

    private const int ErrorCancelled = 1223;

    public enum InstallResult { Installed, Cancelled, Failed }

    /// <summary>
    /// Input : 포트, 이 exe 경로
    /// Output: 두 규칙이 모두 이 exe·포트를 가리키는가
    /// 핵심 로직: <c>netsh advfirewall firewall show rule</c> 은 관리자 권한 없이 읽힌다. 출력의 항목 이름은 Windows 언어로
    ///           바뀌므로 이름 대신 "exe 경로와 포트 문자열이 들어 있는가" 로 판단한다. exe 를 옮겼으면(경로가 다르면)
    ///           false 가 되어 다시 추가하라고 안내된다.
    /// </summary>
    public static bool AreRulesInstalled(int port, string? exePath)
    {
        if (string.IsNullOrEmpty(exePath) || !OperatingSystem.IsWindows()) return false;
        return RuleMatches(LanRuleName, port, exePath) && RuleMatches(TailscaleRuleName, port, exePath);
    }

    /// <summary>규칙이 있는데 이 exe 를 가리키지 않는가 — 다른 폴더에서 쓰다 옮겨 온 경우다(#390). 규칙이 없으면 false.</summary>
    public static bool PointsToAnotherExe(string exePath) =>
        OperatingSystem.IsWindows() && (IsForAnotherExe(ReadRule(LanRuleName), exePath) || IsForAnotherExe(ReadRule(TailscaleRuleName), exePath));

    internal static bool IsForAnotherExe(string? rule, string exePath) =>
        rule is not null && !rule.Contains(exePath, StringComparison.OrdinalIgnoreCase);

    private static bool RuleMatches(string name, int port, string exePath) =>
        ReadRule(name) is { } rule
        && rule.Contains(exePath, StringComparison.OrdinalIgnoreCase)
        && rule.Contains(port.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);

    /// <summary>그 이름의 규칙을 netsh 가 출력한 그대로. 규칙이 없거나 읽지 못하면 null.</summary>
    private static string? ReadRule(string name)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(SystemBinaryPath("netsh.exe"), $"advfirewall firewall show rule name=\"{name}\" verbose")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = OemEncoding(),
            });
            if (p is null) return null;
            var output = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(10_000)) { p.Kill(); return null; }
            return p.ExitCode == 0 ? output : null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// netsh 는 콘솔 OEM 코드 페이지(한국어 Windows 는 949)로 출력한다. UTF-8 로 읽으면 한글 exe 경로가 깨져
    /// 규칙이 있는데도 "없음" 으로 판단하므로 OEM 코드 페이지로 읽는다.
    /// </summary>
    private static Encoding OemEncoding()
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            return Encoding.UTF8;
        }
    }

    /// <summary>
    /// Input : 포트, exe 경로
    /// Output: 설치됨 / 사용자가 UAC 를 취소함 / 실패
    /// 핵심 로직: 관리자 PowerShell 을 <c>-EncodedCommand</c>(UTF-16 base64)로 띄운다. 배치·cmd 인용 규칙은 한글·공백 경로에서
    ///           깨지기 쉽다(AGENTS 레슨: 한글 경로·PowerShell 전환). 같은 이름의 옛 규칙은 지우고 새로 넣는다.
    /// </summary>
    public static async Task<InstallResult> InstallElevatedAsync(int port, string exePath) =>
        await RunElevatedAsync(BuildInstallScript(port, exePath));

    /// <summary>기능을 끈 사용자가 규칙도 지우고 싶을 때.</summary>
    public static async Task<InstallResult> RemoveElevatedAsync() =>
        await RunElevatedAsync(BuildRemoveScript());

    internal static string BuildInstallScript(int port, string exePath)
    {
        var exe = PsQuote(exePath);
        var sb = new StringBuilder(BuildRemoveScript());
        sb.Append($"New-NetFirewallRule -DisplayName {PsQuote(LanRuleName)} -Direction Inbound -Action Allow -Protocol TCP ")
          .Append($"-LocalPort {port} -RemoteAddress LocalSubnet -Profile Private -Program {exe} | Out-Null;");
        sb.Append($"New-NetFirewallRule -DisplayName {PsQuote(TailscaleRuleName)} -Direction Inbound -Action Allow -Protocol TCP ")
          .Append($"-LocalPort {port} -RemoteAddress 100.64.0.0/10 -Profile Any -Program {exe} | Out-Null;");
        return sb.ToString();
    }

    internal static string BuildRemoveScript() =>
        $"Remove-NetFirewallRule -DisplayName {PsQuote(LanRuleName)} -ErrorAction SilentlyContinue;" +
        $"Remove-NetFirewallRule -DisplayName {PsQuote(TailscaleRuleName)} -ErrorAction SilentlyContinue;";

    /// <summary>
    /// PowerShell 작은따옴표 문자열 — ASCII <c>'</c> 뿐 아니라 PowerShell 이 작은따옴표로 해석하는
    /// 유니코드 곡선 따옴표(U+2018~U+201B)도 모두 이중화해 명령 인젝션을 차단한다(#340).
    /// </summary>
    internal static string PsQuote(string value)
    {
        var sb = new StringBuilder(value.Length + 2).Append('\'');
        foreach (var ch in value)
        {
            if (ch is '\'' or '\u2018' or '\u2019' or '\u201A' or '\u201B') sb.Append(ch);
            sb.Append(ch);
        }
        return sb.Append('\'').ToString();
    }

    /// <summary>Windows 시스템 바이너리의 절대 경로(앱 폴더·작업 폴더 바이너리 하이재킹 방어, #340).</summary>
    internal static string SystemBinaryPath(string relativePath)
    {
        if (OperatingSystem.IsWindows() && !string.IsNullOrEmpty(Environment.SystemDirectory))
        {
            var full = Path.Combine(Environment.SystemDirectory, relativePath);
            if (File.Exists(full)) return full;
        }
        return Path.GetFileName(relativePath);
    }

    // 여기에 $env:PSModulePath 를 Windows 폴더로 고정하는 앞머리를 넣지 않는다 — AhnLab V3 가 powershell.exe 실행 자체를 막아
    // (액세스 거부) 규칙 추가 버튼이 실패한다(#386, 2026-12-22 실측). 막으려던 가짜 모듈은 이미 이 사용자로 실행되는 악성 코드가 있어야 한다.
    private static async Task<InstallResult> RunElevatedAsync(string script)
    {
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes("$ErrorActionPreference='Stop';" + script));
        try
        {
            using var p = Process.Start(new ProcessStartInfo(
                SystemBinaryPath(@"WindowsPowerShell\v1.0\powershell.exe"),
                $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand {encoded}")
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (p is null) return InstallResult.Failed;
            await p.WaitForExitAsync();
            return p.ExitCode == 0 ? InstallResult.Installed : InstallResult.Failed;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return InstallResult.Cancelled;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return InstallResult.Failed;
        }
    }
}
