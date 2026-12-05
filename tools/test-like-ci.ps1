#requires -Version 7.0
<#
.SYNOPSIS
    릴리스 전에 PC 테스트를 CI(windows-latest 러너)와 비슷한 조건으로 여러 번 돌린다(#213).

.DESCRIPTION
    로컬에서 네 번 돌려도 안 보이던 경합이 CI 러너에서 바로 드러나 태그를 다시 단 일이 있었다. 이 PC 는 코어가 많아
    테스트 컬렉션이 넉넉하게 병렬로 돌고, 러너는 vCPU 4 개라 같은 테스트가 더 빽빽하게 겹친다. 그래서:
      - CI 와 같은 명령(Release 구성, Category!=Network)을 쓴다.
      - DOTNET_PROCESSOR_COUNT 로 테스트 프로세스가 보는 코어 수를 러너와 같게 줄인다. xUnit 의 기본 병렬 수와 스레드 풀
        크기가 이 값을 따른다(.NET 6+). 실제 CPU 를 묶는 것은 아니다 — 다른 일로 PC 가 바쁘면 그만큼 더 빡빡해진다.
      - 여러 번 돌려 한 번이라도 실패하면 실패로 끝낸다. 회차마다 TRX 를 남기고, 실패한 테스트 이름을 모아 보여 준다.
    빌드는 한 번만 하고 회차마다 --no-build 로 돈다.

.PARAMETER Repeat
    돌릴 횟수. 기본 3.

.PARAMETER Cores
    테스트 프로세스에 보일 코어 수. 기본 4(GitHub windows-latest 러너).

.PARAMETER Filter
    dotnet test --filter 값. 기본은 CI 게이트와 같은 "Category!=Network".

.PARAMETER ResultsDir
    TRX 를 남길 폴더. 기본은 %TEMP%\cut-test-like-ci\<시각>.

.EXAMPLE
    pwsh tools/test-like-ci.ps1
    pwsh tools/test-like-ci.ps1 -Repeat 5 -Cores 2
#>
param(
    [ValidateRange(1, 50)][int]$Repeat = 3,
    [ValidateRange(1, 256)][int]$Cores = 4,
    [string]$Filter = 'Category!=Network',
    [string]$ResultsDir
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'ClaudeUsageTray.Tests/ClaudeUsageTray.Tests.csproj'
if (-not $ResultsDir) {
    $ResultsDir = Join-Path ([IO.Path]::GetTempPath()) ("cut-test-like-ci\" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
New-Item -ItemType Directory -Force -Path $ResultsDir | Out-Null

Write-Host "빌드(Release) — $project"
dotnet build $project -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "빌드 실패 (exit $LASTEXITCODE)" }

$previousCount = $env:DOTNET_PROCESSOR_COUNT
$runs = @()
try {
    $env:DOTNET_PROCESSOR_COUNT = "$Cores"
    for ($i = 1; $i -le $Repeat; $i++) {
        $trx = "run-$i.trx"
        Write-Host ""
        Write-Host "[$i/$Repeat] dotnet test -c Release --filter `"$Filter`" (코어 $Cores 개로 보이게)"
        $watch = [Diagnostics.Stopwatch]::StartNew()
        dotnet test $project -c Release --no-build --nologo --filter $Filter `
            --logger "trx;LogFileName=$trx" --results-directory $ResultsDir
        $exit = $LASTEXITCODE
        $watch.Stop()

        $failed = @()
        $trxPath = Join-Path $ResultsDir $trx
        if (Test-Path $trxPath) {
            [xml]$doc = Get-Content -Raw -LiteralPath $trxPath
            $failed = @($doc.TestRun.Results.UnitTestResult | Where-Object { $_.outcome -eq 'Failed' } | ForEach-Object { $_.testName })
        }
        $runs += [pscustomobject]@{ Run = $i; Exit = $exit; Seconds = [math]::Round($watch.Elapsed.TotalSeconds); Failed = $failed }
    }
}
finally {
    $env:DOTNET_PROCESSOR_COUNT = $previousCount
}

Write-Host ""
Write-Host "결과 (TRX: $ResultsDir)"
foreach ($r in $runs) {
    $state = if ($r.Exit -eq 0) { '통과' } else { "실패(exit $($r.Exit))" }
    Write-Host ("  {0}회차: {1}, {2}초" -f $r.Run, $state, $r.Seconds)
    foreach ($name in $r.Failed) { Write-Host "      - $name" }
}

$bad = @($runs | Where-Object { $_.Exit -ne 0 })
if ($bad.Count -gt 0) {
    Write-Host ""
    Write-Host "$($bad.Count)/$Repeat 회 실패 — 한 번만 실패한 테스트도 CI 에서 태그를 다시 달게 만든다. 원인을 잡은 뒤 릴리스한다."
    exit 1
}
Write-Host "모든 회차 통과"
