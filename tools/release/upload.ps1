<#
.SYNOPSIS
    Publishes the release built by pack.ps1 to GitHub Releases, where installed copies find their updates.
    Uploading is public: run it only when you've decided to publish this version.
.NOTES
    Uses the GitHub CLI's sign-in for the token; nothing is stored. -Draft leaves the release unpublished for a last look.
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $Output = 'E:\AldrenData\releases',
    [switch] $Draft
)
$ErrorActionPreference = 'Stop'
$vpk = 'E:\AldrenData\tools\vpk\vpk.exe'
$token = gh auth token
if ($LASTEXITCODE -ne 0 -or -not $token) { throw 'The GitHub CLI is not signed in (gh auth login).' }

$arguments = @(
    'upload', 'github', '--repoUrl', 'https://github.com/JustinDCosta/ALDREN', '--outputDir', $Output,
    '--tag', "v$Version", '--releaseName', "ALDREN $Version", '--token', $token
)
if (-not $Draft) {
    $arguments += '--publish'
}

& $vpk @arguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Output "Release $Version uploaded$(if ($Draft) { ' as a draft' })."
