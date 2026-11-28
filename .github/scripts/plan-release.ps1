#Requires -Version 7.0
<#
.SYNOPSIS
    Works out whether the commits on this checkout should cause a release, and if so which version and which notes.

.DESCRIPTION
    Run from a checkout with full history and tags. Writes the release notes to -NotesPath and, when running
    in GitHub Actions, sets these step outputs:

      release         true or false
      version         for example 1.4.0
      tag             for example v1.4.0
      previous-tag    the last release's tag, empty for the first release
      bump            initial, major, minor, patch or release-as

    Outside GitHub Actions it prints the same information.
#>
[CmdletBinding()]
param(
    # For example https://github.com/owner/repo. Used for links in the notes.
    [string]$RepositoryUrl = '',

    # The version of the first release, whatever the commits are.
    [string]$InitialVersion = '1.0.0',

    [string]$NotesPath = 'release-notes.md',

    [string]$RepositoryPath = '.'
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Release.psm1') -Force

function Write-ActionOutput([string]$Name, [string]$Value) {
    if ($env:GITHUB_OUTPUT) { Add-Content -LiteralPath $env:GITHUB_OUTPUT -Value "$Name=$Value" }
    else { Write-Host "$Name=$Value" }
}

function Write-Summary([string[]]$Lines) {
    if ($env:GITHUB_STEP_SUMMARY) { Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $Lines }
    else { $Lines | ForEach-Object { Write-Host $_ } }
}

$last = Get-LastRelease -RepositoryPath $RepositoryPath
$commits = @(Get-ReleaseCommits -Since $last.Tag -RepositoryPath $RepositoryPath)
$plan = Get-NextVersion -Commits $commits -LastVersion $last.Version -InitialVersion $InitialVersion

$summary = [System.Collections.Generic.List[string]]::new()
$summary.Add('## Release plan')
$summary.Add('')
$summary.Add($(if ($last) { "Last release: ``$($last.Tag)``. Commits since then: $($commits.Count)." } else { "No release yet. Commits: $($commits.Count)." }))
$summary.Add('')

$ignored = @($commits | Where-Object { -not $_.IsConventional })
if ($ignored.Count -gt 0) {
    $summary.Add('Not Conventional Commits, so they were ignored:')
    foreach ($commit in $ignored) { $summary.Add("- ``$($commit.Sha.Substring(0, 7))`` $($commit.Subject)") }
    $summary.Add('')
}

if ($null -eq $plan) {
    $summary.Add('**No release.** No commit since the last release is a `feat`, a `fix`, a `perf` or a breaking change.')
    Write-Summary $summary
    Write-ActionOutput 'release' 'false'
    return
}

$previousTag = if ($last) { $last.Tag } else { '' }
$notes = New-Changelog -Commits $commits -Version $plan.Version -PreviousTag $previousTag -RepositoryUrl $RepositoryUrl
[System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($NotesPath, (Resolve-Path $RepositoryPath).Path), $notes, [System.Text.UTF8Encoding]::new($false))

$summary.Add("**Release v$($plan.Version)** ($($plan.Bump)).")
$summary.Add('')
$summary.Add($notes)
Write-Summary $summary

Write-ActionOutput 'release' 'true'
Write-ActionOutput 'version' $plan.Version
Write-ActionOutput 'tag' "v$($plan.Version)"
Write-ActionOutput 'previous-tag' $previousTag
Write-ActionOutput 'bump' $plan.Bump
