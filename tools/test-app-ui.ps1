#requires -Version 7.0
<#
.SYNOPSIS
    켜 둔 앱의 트레이·팝업·SQLite·WebView2 가 실제로 도는지 본다(#390). tools/test-installer.ps1 이 .NET 10 만 있는 환경에서 부른다.
.DESCRIPTION
    트레이 아이콘이 Windows 셸에 등록됐는지 묻고, 셸이 클릭 때 보내는 것과 같은 메시지로 팝업을 연 뒤 화면의 글자를 읽는다.
    화면은 $OutDir\popup.png 로 남긴다.
#>
param([Parameter(Mandatory)][Diagnostics.Process]$Process, [Parameter(Mandatory)][string]$OutDir)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices; using System.Text;
public static class Win {
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct IconId { public int Size; public IntPtr Window; public uint Id; public Guid Guid; }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int L, T, R, B; }
    [DllImport("shell32")] static extern int Shell_NotifyIconGetRect(ref IconId id, out Rect r);
    public static List<IntPtr> Windows(int pid) { var list = new List<IntPtr>(); EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == pid) list.Add(h); return true; }, IntPtr.Zero); return list; }
    public static IntPtr Visible(int pid, string title) { foreach (var h in Windows(pid)) { var s = new StringBuilder(200); GetWindowText(h, s, 200); if (IsWindowVisible(h) && s.ToString() == title) return h; } return IntPtr.Zero; }
    public static IntPtr TrayWindow(int pid) { foreach (var h in Windows(pid)) for (uint i = 0; i < 5; i++) { var id = new IconId { Size = Marshal.SizeOf<IconId>(), Window = h, Id = i }; Rect r; if (Shell_NotifyIconGetRect(ref id, out r) == 0) return h; } return IntPtr.Zero; }
}
'@

function Check($what, [bool]$ok) { if (-not $ok) { throw "실패: $what" }; Write-Host "  ok  $what" }
function WaitFor([scriptblock]$get, [int]$seconds = 40) {
    $until = (Get-Date).AddSeconds($seconds)
    do { $value = & $get; if ($value) { return $value }; Start-Sleep -Milliseconds 300 } while ((Get-Date) -lt $until)
}
$popup = { $h = [Win]::Visible($Process.Id, 'Claude Usage'); if ($h -ne [IntPtr]::Zero) { [Windows.Automation.AutomationElement]::FromHandle($h) } }
function Texts($window) {
    $window.FindAll('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Text)) |
        ForEach-Object { $_.Current.Name }
}
function Screenshot($name) {
    $area = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($area.Width, $area.Height)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($area.Location, [Drawing.Point]::Empty, $area.Size)
    $bitmap.Save("$OutDir\$name.png"); $graphics.Dispose(); $bitmap.Dispose()
}

$tray = WaitFor { $h = [Win]::TrayWindow($Process.Id); if ($h -ne [IntPtr]::Zero) { $h } }
Check '트레이 아이콘이 Windows 에 등록됨' ($null -ne $tray)

# WinForms NotifyIcon 이 셸에게서 클릭을 받는 메시지(WM_USER + 1024)
$null = [Win]::PostMessage($tray, 0x800, [IntPtr]1, [IntPtr]0x201)
$null = [Win]::PostMessage($tray, 0x800, [IntPtr]1, [IntPtr]0x202)
$window = WaitFor $popup 15
Check '트레이를 누르면 팝업이 열림' ($null -ne $window)

$row = WaitFor {
    $window.FindAll('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)) |
        # 목록 줄은 "OpenCode, 1 요청, …" 처럼 보이는 값을 이름으로 말한다(ProviderRowPeer) — 템플릿 안 글자는 접근성 트리에 없다
        Where-Object { $_.Current.Name -match '^OpenCode\b' } | Select-Object -First 1
}
Check '팝업에 OpenCode 가 보임' ($null -ne $row)
if (-not ((Texts $window) -match '8\.6')) { $row.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
$read = WaitFor { (Texts $window) -match '^8\.6' } 15
Screenshot 'popup'
Write-Host "  화면 글자: $((Texts $window) -join ' | ')"
Check "SQLite 로 읽은 토큰이 팝업에 보임($read)" ([bool]$read)

$profileFolder = "$env:APPDATA\ClaudeUsageTray\ClaudeConsoleSession\EBWebView"
$browser = WaitFor { Get-CimInstance Win32_Process -Filter "Name='msedgewebview2.exe'" | Where-Object { $_.CommandLine -like "*ClaudeConsoleSession*" } | Select-Object -First 1 } 20
Check 'WebView2 가 브라우저를 띄우고 세션 폴더를 만듦' (($null -ne $browser -or (Test-Path "$profileFolder\Local State")) -and (Test-Path $profileFolder))
Check '앱이 계속 떠 있음' (-not $Process.HasExited)
