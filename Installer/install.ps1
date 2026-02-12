[CmdletBinding()]
param(
    [string]$InstallPath = "$env:ProgramFiles\AudioAutoPlayer",
    [switch]$SkipAdminCheck,
    [switch]$NoShortcut
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

if (-not $SkipAdminCheck -and -not (Test-IsAdministrator)) {
    throw "Please run this installer as Administrator (Run as administrator)."
}

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = (Resolve-Path (Join-Path $scriptRoot "..")).Path
$projectPath = Join-Path $repoRoot "AudioPlayer\AudioPlayer.csproj"
$publishPath = Join-Path $repoRoot "publish"

if (-not (Test-Path $projectPath)) {
    throw "Project file not found: $projectPath"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "dotnet CLI not found in PATH. Install .NET SDK first."
}

Write-Host "Installing AudioAutoPlayer..." -ForegroundColor Green
Write-Host "Repository root: $repoRoot" -ForegroundColor DarkGray

Write-Host "Publishing application..." -ForegroundColor Yellow
dotnet publish "$projectPath" -c Release -o "$publishPath"

if (-not (Test-Path (Join-Path $publishPath "AudioAutoPlayer.exe"))) {
    throw "Publish output missing AudioAutoPlayer.exe in $publishPath"
}

if (Test-Path $InstallPath) {
    Write-Host "Removing previous installation: $InstallPath" -ForegroundColor Yellow
    Remove-Item -Path $InstallPath -Recurse -Force
}

New-Item -Path $InstallPath -ItemType Directory -Force | Out-Null
Copy-Item -Path (Join-Path $publishPath "*") -Destination $InstallPath -Recurse -Force

if (-not $NoShortcut) {
    $desktopPath = [Environment]::GetFolderPath("Desktop")
    $shortcutPath = Join-Path $desktopPath "AudioAutoPlayer.lnk"
    $wsh = New-Object -ComObject WScript.Shell
    $shortcut = $wsh.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = Join-Path $InstallPath "AudioAutoPlayer.exe"
    $shortcut.WorkingDirectory = $InstallPath
    $shortcut.Save()
    Write-Host "Desktop shortcut created: $shortcutPath" -ForegroundColor DarkGray
}

Write-Host "Installation complete!" -ForegroundColor Green
Write-Host "Installed at: $InstallPath"
