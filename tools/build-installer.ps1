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

$OutDir = (New-Item -ItemType Directory -Force -Path $OutDir).FullName
$script = Join-Path (Split-Path -Parent $PSScriptRoot) 'installer\ClaudeUsageTray.iss'
& $iscc /Qp "/DAppVersion=$Version" "/DAppExe=$Exe" "/O$OutDir" $script
if ($LASTEXITCODE -ne 0) { throw "설치 파일을 만들지 못했습니다(ISCC $LASTEXITCODE)." }

$setup = Get-Item -LiteralPath (Join-Path $OutDir 'ClaudeUsageTray-Setup.exe')
Write-Host "$($setup.FullName) — $([math]::Round($setup.Length / 1MB, 1)) MB"
