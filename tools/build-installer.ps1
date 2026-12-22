#requires -Version 7.0
<#
.SYNOPSIS
    발행한 ClaudeUsageTray.exe 로 설치 파일 ClaudeUsageTray-Setup.exe 를 만든다(#390, installer/ClaudeUsageTray.iss).

.DESCRIPTION
    릴리스에 올리는 exe 와 똑같은 파일을 담는다 — 설치한 앱이 그 뒤로 서명된 업데이트를 받는 데 필요한 공개키도 그 exe 에 들어 있다.
    Inno Setup 6.7 이상이 필요하다(GitHub windows-latest 러너에 들어 있다).
#>
param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$Version,
    [string]$OutDir = '.'
)

$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "버전은 1.2.3 형식이어야 합니다: $Version" }
$Exe = (Resolve-Path -LiteralPath $Exe).Path
$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($Exe)
$exeVersion = "$($info.FileMajorPart).$($info.FileMinorPart).$($info.FileBuildPart)"
if ($exeVersion -ne $Version) { throw "exe 의 버전($exeVersion)이 $Version 이 아닙니다." }

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 이 없습니다." }

$csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" # Windows 에 들어 있는 .NET Framework 4 컴파일러

$OutDir = (New-Item -ItemType Directory -Force -Path $OutDir).FullName
$installer = Join-Path (Split-Path -Parent $PSScriptRoot) 'installer'
$work = (New-Item -ItemType Directory -Force -Path (Join-Path ([IO.Path]::GetTempPath()) "cut-installer-$PID")).FullName

# 설치 엔진을 %TEMP% 밖에서 돌리는 실행기(installer/Launcher.cs). $Payload 가 있으면 그것을 품은 설치 파일, 없으면 제거용이다.
function Build-Launcher([string]$Output, [string]$Title, [string]$Payload) {
    $info = Join-Path $work 'AssemblyInfo.cs'
    @"
using System.Reflection;
[assembly: AssemblyTitle("$Title")]
[assembly: AssemblyProduct("Claude Usage Tray")]
[assembly: AssemblyCompany("jeiel85")]
[assembly: AssemblyVersion("$Version.0")]
[assembly: AssemblyFileVersion("$Version.0")]
"@ | Set-Content -LiteralPath $info -Encoding utf8BOM
    $options = @('/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/warnaserror+', '/codepage:65001', "/out:$Output",
        "/win32icon:$(Join-Path $installer '..\ClaudeUsageTray\icon.ico')", "/win32manifest:$(Join-Path $installer 'Launcher.manifest')",
        '/reference:System.dll', '/reference:System.Windows.Forms.dll')
    if ($Payload) { $options += "/resource:$Payload,setup.exe" }
    & $csc @options (Join-Path $installer 'Launcher.cs') $info
    if ($LASTEXITCODE -ne 0) { throw "실행기를 만들지 못했습니다(csc $LASTEXITCODE)." }
}

$uninstaller = Join-Path $work 'uninstall.exe'
Build-Launcher $uninstaller 'Claude Usage Tray Uninstall'
& $iscc /Qp "/DAppVersion=$Version" "/DAppExe=$Exe" "/DUninstaller=$uninstaller" "/O$work" (Join-Path $installer 'ClaudeUsageTray.iss')
if ($LASTEXITCODE -ne 0) { throw "설치 파일을 만들지 못했습니다(ISCC $LASTEXITCODE)." }

Build-Launcher (Join-Path $OutDir 'ClaudeUsageTray-Setup.exe') 'Claude Usage Tray Setup' (Join-Path $work 'ClaudeUsageTray-Setup.exe')
Remove-Item -LiteralPath $work -Recurse -Force
$setup = Get-Item -LiteralPath (Join-Path $OutDir 'ClaudeUsageTray-Setup.exe')
Write-Host "$($setup.FullName) — $([math]::Round($setup.Length / 1MB, 1)) MB"
