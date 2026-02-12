[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Version = "1.0.0"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = (Resolve-Path (Join-Path $scriptRoot "..")).Path
$projectPath = Join-Path $repoRoot "AudioPlayer\AudioPlayer.csproj"
$publishPath = Join-Path $repoRoot "publish"
$issPath = Join-Path $scriptRoot "AudioAutoPlayer.iss"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "dotnet CLI not found in PATH. Install .NET SDK first."
}

$iscc = (Get-Command ISCC -ErrorAction SilentlyContinue)
$isccPath = $null

if ($iscc) {
    $isccPath = $iscc.Source
}
else {
    $candidatePaths = @(
        "C:\Program Files\Inno Setup 6\ISCC.exe",
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    )

    foreach ($candidate in $candidatePaths) {
        if (Test-Path $candidate) {
            $isccPath = $candidate
            break
        }
    }
}

if (-not $isccPath) {
    throw "Inno Setup Compiler (ISCC) not found. Install Inno Setup then run again."
}

Write-Host "Publishing app ($Configuration)..." -ForegroundColor Yellow
dotnet publish "$projectPath" -c $Configuration -o "$publishPath"

if (-not (Test-Path (Join-Path $publishPath "AudioAutoPlayer.exe"))) {
    throw "Publish output missing AudioAutoPlayer.exe in $publishPath"
}

$tempIss = Join-Path $scriptRoot "AudioAutoPlayer.generated.iss"
$issContent = Get-Content $issPath -Raw
$versionLine = '#define MyAppVersion "' + $Version + '"'
$issContent = $issContent -replace '#define MyAppVersion ".*"', $versionLine
Set-Content -Path $tempIss -Value $issContent -Encoding UTF8

Write-Host "Building installer with Inno Setup..." -ForegroundColor Yellow
& $isccPath "$tempIss"

Remove-Item $tempIss -Force

Write-Host "Installer created at:" -ForegroundColor Green
Write-Host "  $scriptRoot\AudioAutoPlayer-Setup.exe"
