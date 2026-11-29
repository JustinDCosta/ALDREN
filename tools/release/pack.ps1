<#
.SYNOPSIS
    Builds a Velopack release of ALDREN (Setup.exe, full and delta packages) into E:\AldrenData\releases.
    Nothing is installed or uploaded: run Setup.exe yourself to install, and tools\release\upload.ps1 to publish.
.NOTES
    vpk is installed as a local tool in E:\AldrenData\tools\vpk, pinned to the Velopack library's version.
    Package ID AldrenApp: Velopack installs to %LOCALAPPDATA%\<ID> and deletes that folder on uninstall, and
    %LOCALAPPDATA%\Aldren holds ALDREN's database and logs (ADR-0015). .NET is bundled, so Setup installs no runtime.
    -FromGitHub downloads the latest published release first, so the new one comes with a small delta update.
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $Output = 'E:\AldrenData\releases',
    [string] $Notes,
    [switch] $FromGitHub
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$vpkVersion = '1.2.161'
$tools = 'E:\AldrenData\tools\vpk'
$vpk = Join-Path $tools 'vpk.exe'
$repository = 'https://github.com/JustinDCosta/ALDREN'

if (-not (Test-Path $vpk)) {
    dotnet tool install vpk --version $vpkVersion --tool-path $tools
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$stage = Join-Path $Output 'stage'
if (Test-Path $stage) {
    Remove-Item -Recurse -Force $stage
}

& (Join-Path $root 'tools\dev\publish-local.ps1') -Destination $stage -Configuration Release -SelfContained -Version $Version
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if ($FromGitHub) {
    & $vpk download github --repoUrl $repository --outputDir $Output
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$arguments = @(
    'pack', '--packId', 'AldrenApp', '--packTitle', 'ALDREN', '--packAuthors', "Justin D'COSTA", '--packVersion', $Version,
    '--packDir', $stage, '--mainExe', 'Aldren.Core.exe', '--runtime', 'win-x64', '--shortcuts', 'StartMenuRoot',
    '--icon', (Join-Path $stage 'Assets\aldren.ico'), '--outputDir', $Output,
    # A branded splash instead of Velopack's "Installing ALDREN v1.2.3" box: no version in the install window.
    '--splashImage', (Join-Path $PSScriptRoot 'splash.png'), '--splashProgressColor', '#40DCFF'
)
if ($Notes) {
    $arguments += @('--releaseNotes', $Notes)
}

& $vpk @arguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Output "Release $Version written to $Output"
