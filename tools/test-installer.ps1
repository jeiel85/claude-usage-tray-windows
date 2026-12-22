#requires -Version 7.0
<#
.SYNOPSIS
    설치 파일을 실제로 설치·이전·제거해 확인한다(#390). 버려도 되는 Windows(GitHub 러너)에서만 돈다.

.DESCRIPTION
    자동 시작·앱 목록·.NET 등록 정보를 바꾸고 앱을 켜고 끄므로 쓰는 PC 에서는 실행을 거부한다.
    확인하는 것: 설치·제거 엔진이 %TEMP% 밖의 본인 전용 폴더에서 돎, .NET 10 만 있을 때 트레이·팝업·SQLite·WebView2, 새 설치, 앱이 켜지고 앱 목록의 버전을 맞춤, 앱이 떠 있으면 설치를 멈추고 앱을 끄지 않음, .NET 10 만 있을 때 실행,
    업데이트로 바뀐 exe 까지 제거하고 설정은 남김, 다른 폴더의 포터블에서 이전, 꺼 둔 자동 시작 유지, 더 새 버전 유지, .NET 이 없을 때 알림.
    사람이 누르는 화면(옛 파일 지우기·방화벽 규칙 지우기 질문)은 조용한 설치에서 '아니요' 로 지나가므로 여기서 보지 못한다.
#>
param(
    [Parameter(Mandatory)][string]$Setup,
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$Version
)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw '이 검사는 GitHub 러너에서만 돌립니다(자동 시작·레지스트리를 바꿈).' }

$Setup = (Resolve-Path -LiteralPath $Setup).Path
$Exe = (Resolve-Path -LiteralPath $Exe).Path
$app = "$env:LOCALAPPDATA\Programs\ClaudeUsageTray"
$installed = "$app\ClaudeUsageTray.exe"
$shortcut = [Environment]::GetFolderPath('Programs') + '\Claude Usage Tray.lnk'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runtimes = 'HKLM:\SOFTWARE\WOW6432Node\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App'
$settings = "$env:USERPROFILE\.claude\claude-usage-tray.json"
$work = (New-Item -ItemType Directory -Force "$env:RUNNER_TEMP\installer-test").FullName
$source = Get-Content -Raw (Join-Path (Split-Path -Parent $PSScriptRoot) 'installer\ClaudeUsageTray.iss')
$appId = [regex]::Match($source, 'AppId=\{(\{[0-9A-F-]+\})').Groups[1].Value
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\${appId}_is1"

$private = "$env:LOCALAPPDATA\ClaudeUsageTray\setup"

function Step($name) { Write-Host "`n== $name" }
function Check($what, [bool]$ok) { if (-not $ok) { throw "실패: $what" }; Write-Host "  ok  $what" }
function Autostart { (Get-ItemProperty $run -ErrorAction SilentlyContinue).ClaudeUsageTray }
function ListedVersion { (Get-ItemProperty $uninstallKey -ErrorAction SilentlyContinue).DisplayVersion }
function Same($a, $b) { (Get-FileHash $a).Hash -eq (Get-FileHash $b).Hash }
function WaitFor([scriptblock]$condition, [int]$seconds = 40) {
    $until = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $until) { if (& $condition) { return $true }; Start-Sleep -Milliseconds 300 }
    return $false
}
function Install([string]$log) {
    $p = Start-Process $Setup "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$work\$log.log`"" -PassThru
    if (-not $p.WaitForExit(120000)) { $p.Kill($true); throw "설치가 2분 안에 끝나지 않음($log)" }
    $p.ExitCode
}
function Uninstall {
    $command = (Get-ItemProperty $uninstallKey).UninstallString
    Check '앱 목록의 제거가 실행기를 가리킴' ($command -eq "`"$app\uninstall.exe`"")
    Start-Process $command.Trim('"') "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$work\uninstall.log`""
    $engine = $null
    $until = (Get-Date).AddSeconds(20)
    # 막 뜬 프로세스는 .Path 가 exe 가 아니라 먼저 올라온 ntdll.dll 일 수 있다(러너에서 한 번 실패) — 엔진 이름이 읽힐 때까지 본다.
    while (-not $engine -and (Get-Date) -lt $until) {
        $engine = (Get-Process '_unins*' -ErrorAction SilentlyContinue).Path | Where-Object { $_ -like '*\_unins*' } | Select-Object -First 1
    }
    Check "제거 엔진이 본인 전용 폴더에서 돎($engine)" ("$engine" -like "$private\*")
    # 제거 프로그램은 자기 복사본으로 이어 돌기 때문에 폴더가 사라질 때까지 본다.
    Check '제거하면 설치 폴더와 앱 목록 항목이 사라짐' (WaitFor { -not (Test-Path $app) -and -not (Test-Path $uninstallKey) })
}
# 앱 목록의 버전을 틀리게 해 두고 켠다 — 앱이 바로잡으면 시작이 끝까지 간 것이다(오류 창만 띄운 프로세스는 통과하지 못한다).
function StartApp {
    Set-ItemProperty $uninstallKey DisplayVersion '0.0.1'
    $p = Start-Process $installed -PassThru
    Check '앱이 켜지고 앱 목록의 버전을 맞춤' (WaitFor { (ListedVersion) -eq $Version })
    Check '앱이 설정 파일을 만듦' (WaitFor { Test-Path $settings })
    Check '앱이 계속 떠 있음' (-not $p.HasExited)
    $p
}
function StopApp($p) { $p.Kill($true); $p.WaitForExit() }

try {
    Step '새 설치'
    Check '설치 성공' ((Install 'fresh') -eq 0)
    Check '릴리스와 같은 exe' (Same $installed $Exe)
    Check '자동 시작이 설치한 exe 를 가리킴' ((Autostart) -eq "`"$installed`"")
    Check '시작 메뉴 바로 가기' (Test-Path $shortcut)
    Check '앱 목록에 버전이 보임' ((ListedVersion) -eq $Version)
    $others = (Get-Acl $installed).Access | Where-Object {
        $_.AccessControlType -eq 'Allow' -and "$($_.FileSystemRights)" -match 'FullControl|Modify|Write' -and
        "$($_.IdentityReference)" -notin 'NT AUTHORITY\SYSTEM', 'BUILTIN\Administrators', "$env:USERDOMAIN\$env:USERNAME" }
    Check '본인·관리자·SYSTEM 만 exe 를 바꿀 수 있음' (-not $others)

    $engine = [regex]::Match((Get-Content -Raw "$work\fresh.log"), 'Created (?:protected )?temporary directory: (.+?)\r?\n').Groups[1].Value
    Check "설치 엔진이 본인 전용 폴더에서 돎($engine)" ($engine -like "$private\*")
    Check '설치 끝에 켜는 앱은 원래 TMP 를 씀' ((Get-Content -Raw "$work\fresh.log").Contains("temp for the app is $env:TMP"))
    $acl = Get-Acl $private
    $who = $acl.Access | ForEach-Object { "$($_.IdentityReference)" } | Sort-Object -Unique
    Check "그 폴더는 상속을 끊고 본인·관리자·SYSTEM 만 씀($($who -join ', '))" ($acl.AreAccessRulesProtected -and
        -not ($who | Where-Object { $_ -notin 'NT AUTHORITY\SYSTEM', 'BUILTIN\Administrators', "$env:USERDOMAIN\$env:USERNAME" }))
    Check '설치가 끝나면 비움' (-not (Get-ChildItem $private))

    Step '앱 실행, 떠 있을 때 다시 설치'
    $p = StartApp
    Check '설치를 멈춤' ((Install 'running') -ne 0)
    Check '떠 있던 앱을 끄지 않음' (-not $p.HasExited)
    StopApp $p

    Step '.NET 10 만 있는 PC'
    $dotnet = "$env:ProgramFiles\dotnet"
    $only10 = "$work\dotnet10"
    foreach ($part in 'host\fxr', 'shared\Microsoft.NETCore.App', 'shared\Microsoft.WindowsDesktop.App') {
        $latest = Get-ChildItem "$dotnet\$part" -Directory | Where-Object Name -match '^10\.\d+\.\d+$' | Sort-Object { [version]$_.Name } | Select-Object -Last 1
        if (-not $latest) { throw "러너에 .NET 10($part)이 없습니다." }
        $null = New-Item -ItemType Directory -Force "$only10\$part"
        Copy-Item $latest.FullName "$only10\$part\$($latest.Name)" -Recurse
    }
    # SQLite: 오늘 쓴 OpenCode 토큰 8,640,000. WebView2: Console 을 연결해 둔 PC 처럼 보이면 시작할 때 자동으로 조회한다.
    $db = (New-Item -ItemType Directory -Force "$env:USERPROFILE\.local\share\opencode").FullName + '\opencode.db'
    python -c "import sqlite3,json,time,sys; c=sqlite3.connect(sys.argv[1]); c.execute('CREATE TABLE message (data TEXT NOT NULL)'); c.execute('INSERT INTO message VALUES (?)',(json.dumps(dict(role='assistant',time=dict(created=int(time.time()*1000)),tokens=dict(input=8640000,output=100,cache=dict(read=0,write=0)),cost=0)),)); c.commit()" $db
    if ($LASTEXITCODE -ne 0) { throw 'SQLite 시험 파일을 만들지 못했습니다.' }
    $console = (New-Item -ItemType Directory -Force "$env:APPDATA\ClaudeUsageTray\ClaudeConsoleSession").FullName
    [IO.File]::WriteAllText("$console\console-org.txt", [guid]::NewGuid().ToString('D'))
    $env:DOTNET_ROOT = $only10
    try {
        $p = StartApp
        $coreclr = ($p.Modules | Where-Object ModuleName -eq 'coreclr.dll').FileName
        Check ".NET 10 에서 실행됨($coreclr)" ($coreclr -like "$only10\*\10.*")
        & "$PSScriptRoot\test-app-ui.ps1" -Process $p -OutDir $work
        StopApp $p
    }
    finally { Remove-Item Env:DOTNET_ROOT }

    Step '업데이트로 exe 가 바뀐 뒤 제거'
    [IO.File]::WriteAllText("$installed.bak", 'old')
    [IO.File]::WriteAllBytes($installed, [IO.File]::ReadAllBytes($Exe) + [byte[]](0))
    Uninstall
    Check '자동 시작이 지워짐' (-not (Autostart))
    Check '바로 가기가 지워짐' (-not (Test-Path $shortcut))
    Check '앱이 풀어 둔 DLL 이 지워짐' (-not (Test-Path "$env:LOCALAPPDATA\ClaudeUsageTray\native"))
    Get-ChildItem $private -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "  남음  $($_.FullName) ($([math]::Round($_.Length / 1MB, 1)) MB)" }
    Check '설정은 남음' (Test-Path $settings)

    Step '다른 폴더의 포터블에서 이전'
    $portable = (New-Item -ItemType Directory -Force "$work\한글 폴더").FullName + '\ClaudeUsageTray.exe'
    Copy-Item $Exe $portable
    Set-ItemProperty $run ClaudeUsageTray "`"$portable`""
    Check '설치 성공' ((Install 'migrate') -eq 0)
    Check '자동 시작이 새 위치로 바뀜' ((Autostart) -eq "`"$installed`"")
    Check '묻지 않고는 옛 파일을 지우지 않음' (Test-Path $portable)
    Check '옛 위치를 알아봄' ((Get-Content -Raw "$work\migrate.log").Contains("moved from $portable"))

    Step '포터블이 자동 시작을 쓰면 제거해도 그대로'
    Set-ItemProperty $run ClaudeUsageTray "`"$portable`""
    Uninstall
    Check '포터블의 자동 시작이 남음' ((Autostart) -eq "`"$portable`"")
    Remove-ItemProperty $run ClaudeUsageTray

    Step '자동 시작을 꺼 두고 쓰던 사람, .NET 이 없는 PC'
    $versions = Get-Item $runtimes
    $saved = $versions.GetValueNames()
    $saved | ForEach-Object { Remove-ItemProperty $runtimes $_ }
    try { Check '설치 성공' ((Install 'no-runtime') -eq 0) }
    finally { $saved | ForEach-Object { $null = New-ItemProperty $runtimes $_ -Value 1 -PropertyType DWord } }
    Check '자동 시작을 켜지 않음' (-not (Autostart))
    Check '.NET 이 없다고 판단' ((Get-Content -Raw "$work\no-runtime.log").Contains('desktop runtime missing'))
    Check '.NET 이 있으면 있다고 판단' ((Get-Content -Raw "$work\fresh.log").Contains('desktop runtime found'))

    Step '같은 버전 다시 설치 — 바뀐 exe 를 바로잡음'
    [IO.File]::WriteAllBytes($installed, [IO.File]::ReadAllBytes($Exe) + [byte[]](0))
    Check '설치 성공' ((Install 'repair') -eq 0)
    Check '릴리스와 같은 exe' (Same $installed $Exe)

    Step '옛 설치 파일 — 더 새 앱을 되돌리지 않음'
    $newer = "$env:ProgramFiles\PowerShell\7\pwsh.exe" # 버전 정보가 7.x 라 앱(1.x)보다 높다
    Copy-Item $newer $installed -Force
    Check '설치 성공' ((Install 'older') -eq 0)
    Check '더 새 파일을 유지' (Same $installed $newer)
    Uninstall

    Write-Host "`n모두 통과"
}
catch {
    Get-ChildItem "$work\*.log" | ForEach-Object { Write-Host "`n--- $($_.Name)"; Get-Content $_ -Tail 60 }
    throw
}
