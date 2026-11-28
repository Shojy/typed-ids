#Requires -Version 7.0
<#
.SYNOPSIS
    Release logic for the release workflow: which version is next, what changed, and stamping the version.

.DESCRIPTION
    Everything here is a plain function so the tests can drive it against throwaway git repositories.
    The rules are written up in docs/releasing.md. The short version:

      * Commits since the last v<major>.<minor>.<patch> tag are read as Conventional Commits.
      * feat is a minor release, fix and perf are patch releases, and a breaking change is a major release
        (a minor release while the major version is still 0).
      * Any other type, and any commit that is not a Conventional Commit, does not cause a release.
      * A "Release-As: x.y.z" footer on any commit sets the version outright.
#>

Set-StrictMode -Version Latest

# The commit types that cause a release, and the size of the bump each one asks for.
$script:ReleaseTypes = @{ feat = 'minor'; fix = 'patch'; perf = 'patch' }

# How the changelog groups commit types. A type that is not listed here is left out.
$script:ChangelogSections = [ordered]@{
    feat     = 'Features'
    fix      = 'Bug fixes'
    perf     = 'Performance'
    refactor = 'Refactoring'
    docs     = 'Documentation'
    test     = 'Tests'
    build    = 'Build'
    ci       = 'Continuous integration'
    revert   = 'Reverts'
}

function ConvertFrom-CommitMessage {
    <#
    .SYNOPSIS
        Reads a commit message as a Conventional Commit.
    #>
    [CmdletBinding()]
    param(
        [string]$Sha = '',
        [Parameter(Mandatory)][string]$Subject,
        [string]$Body = ''
    )

    $pattern = '^(?<type>[A-Za-z]+)(?:\((?<scope>[^)\r\n]*)\))?(?<bang>!)?:[ \t]+(?<description>\S.*)$'
    $match = [regex]::Match($Subject.Trim(), $pattern)

    # Footers are read from any commit, conventional or not, so a Release-As note is never ignored.
    $breaking = [System.Collections.Generic.List[string]]::new()
    $releaseAs = $null
    $current = $null
    foreach ($line in ($Body -split "\r?\n")) {
        $note = [regex]::Match($line, '^BREAKING[ -]CHANGE:\s*(?<text>.*)$')
        if ($note.Success) {
            if ($null -ne $current) { $breaking.Add($current.Trim()) }
            $current = $note.Groups['text'].Value
            continue
        }

        if ([string]::IsNullOrWhiteSpace($line)) {
            if ($null -ne $current) { $breaking.Add($current.Trim()); $current = $null }
            continue
        }

        $release = [regex]::Match($line, '^Release-As:\s*v?(?<version>\d+\.\d+\.\d+)\s*$', 'IgnoreCase')
        if ($release.Success) {
            if ($null -ne $current) { $breaking.Add($current.Trim()); $current = $null }
            $releaseAs = $release.Groups['version'].Value
            continue
        }

        if ($null -ne $current) { $current += ' ' + $line.Trim() }
    }
    if ($null -ne $current) { $breaking.Add($current.Trim()) }

    $description = if ($match.Success) { $match.Groups['description'].Value.Trim() } else { $Subject.Trim() }

    # A squash merge adds the pull request number to the end of the subject: "feat: add x (#12)".
    $pullRequest = $null
    $reference = [regex]::Match($description, '\s*\(#(?<number>\d+)\)\s*$')
    if ($reference.Success) {
        $pullRequest = [int]$reference.Groups['number'].Value
        $description = $description.Substring(0, $reference.Index).TrimEnd()
    }

    [pscustomobject]@{
        Sha            = $Sha
        Subject        = $Subject.Trim()
        IsConventional = $match.Success
        Type           = if ($match.Success) { $match.Groups['type'].Value.ToLowerInvariant() } else { $null }
        Scope          = if ($match.Success -and $match.Groups['scope'].Success) { $match.Groups['scope'].Value.Trim() } else { $null }
        Description    = $description
        IsBreaking     = $match.Success -and ($match.Groups['bang'].Success -or $breaking.Count -gt 0)
        BreakingNotes  = @($breaking)
        ReleaseAs      = $releaseAs
        PullRequest    = $pullRequest
    }
}

function Get-LastRelease {
    <#
    .SYNOPSIS
        The highest v<major>.<minor>.<patch> tag reachable from HEAD, or $null if there is none.
    #>
    [CmdletBinding()]
    param([string]$RepositoryPath = '.')

    $best = $null
    foreach ($tag in (git -C $RepositoryPath tag --merged HEAD --list 'v*')) {
        $match = [regex]::Match($tag, '^v(?<version>\d+\.\d+\.\d+)$')
        if (-not $match.Success) { continue }   # pre-release tags such as v1.0.0-beta.1 are not releases

        $version = [version]$match.Groups['version'].Value
        if ($null -eq $best -or $version -gt $best.Version) {
            $best = [pscustomobject]@{ Tag = $tag; Version = $version }
        }
    }

    $best
}

function Get-ReleaseCommits {
    <#
    .SYNOPSIS
        The commits since a tag (or all of them), newest first, read as Conventional Commits.
        Merge commits are skipped: the commits inside a merged branch are what count.
    #>
    [CmdletBinding()]
    param(
        [string]$Since,
        [string]$RepositoryPath = '.'
    )

    $range = if ($Since) { "$Since..HEAD" } else { 'HEAD' }
    $unit = [char]0x1f
    $record = [char]0x1e
    $log = (git -C $RepositoryPath log --no-merges "--format=%H%x1f%s%x1f%b%x1e" $range) -join "`n"

    foreach ($entry in ($log -split $record)) {
        $entry = $entry.TrimStart("`r", "`n")
        if ([string]::IsNullOrWhiteSpace($entry)) { continue }

        $parts = $entry -split $unit, 3
        ConvertFrom-CommitMessage -Sha $parts[0] -Subject $parts[1] -Body $(if ($parts.Count -gt 2) { $parts[2] } else { '' })
    }
}

function Get-NextVersion {
    <#
    .SYNOPSIS
        The version the commits ask for, or $null when none of them should cause a release.
    .PARAMETER LastVersion
        The last released version as "major.minor.patch", or empty if nothing has been released.
    .PARAMETER InitialVersion
        The first version ever released. Used whatever the commits are, so a project can start at 0.1.0.
    #>
    [CmdletBinding()]
    param(
        [object[]]$Commits = @(),
        [string]$LastVersion,
        [string]$InitialVersion = '0.1.0'
    )

    # A call such as -Commits (Get-X) with nothing returned arrives as a single $null.
    $commits = @(@($Commits) | Where-Object { $null -ne $_ })
    $last = if ($LastVersion) { [version]$LastVersion } else { $null }

    $requested = @($commits | Where-Object { $_.ReleaseAs } | ForEach-Object { [version]$_.ReleaseAs } | Sort-Object -Descending)
    if ($requested.Count -gt 0) {
        $version = $requested[0]
        if ($null -ne $last -and $version -le $last) {
            throw "Release-As $version is not higher than the last release, $last."
        }

        return [pscustomobject]@{ Version = $version.ToString(3); Bump = 'release-as'; Previous = $last }
    }

    $conventional = @($commits | Where-Object { $_.IsConventional })
    $breaking = @($conventional | Where-Object { $_.IsBreaking })
    $sizes = @($conventional | Where-Object { $script:ReleaseTypes.ContainsKey($_.Type) } | ForEach-Object { $script:ReleaseTypes[$_.Type] })

    if ($breaking.Count -eq 0 -and $sizes.Count -eq 0) { return $null }

    if ($null -eq $last) {
        return [pscustomobject]@{ Version = ([version]$InitialVersion).ToString(3); Bump = 'initial'; Previous = $null }
    }

    $bump = if ($breaking.Count -gt 0) { 'major' } elseif ($sizes -contains 'minor') { 'minor' } else { 'patch' }

    # Before 1.0.0 anything may change, so a breaking change is a minor release. Release-As moves to 1.0.0.
    if ($bump -eq 'major' -and $last.Major -eq 0) { $bump = 'minor' }

    $next = switch ($bump) {
        'major' { [version]::new($last.Major + 1, 0, 0) }
        'minor' { [version]::new($last.Major, $last.Minor + 1, 0) }
        default { [version]::new($last.Major, $last.Minor, $last.Build + 1) }
    }

    [pscustomobject]@{ Version = $next.ToString(3); Bump = $bump; Previous = $last }
}

function New-Changelog {
    <#
    .SYNOPSIS
        Release notes in Markdown: breaking changes first, then one section per commit type.
    .PARAMETER RepositoryUrl
        For example https://github.com/owner/repo. Without it the notes have no links.
    #>
    [CmdletBinding()]
    param(
        [object[]]$Commits = @(),
        [Parameter(Mandatory)][string]$Version,
        [string]$PreviousTag,
        [string]$RepositoryUrl
    )

    $conventional = @(@($Commits) | Where-Object { $null -ne $_ -and $_.IsConventional })
    $lines = [System.Collections.Generic.List[string]]::new()

    function Format-Entry($commit) {
        $text = if ($commit.Scope) { "**$($commit.Scope):** $($commit.Description)" } else { $commit.Description }
        $links = @()
        if ($commit.PullRequest) {
            $links += if ($RepositoryUrl) { "[#$($commit.PullRequest)]($RepositoryUrl/pull/$($commit.PullRequest))" } else { "#$($commit.PullRequest)" }
        }
        if ($commit.Sha) {
            $short = $commit.Sha.Substring(0, [Math]::Min(7, $commit.Sha.Length))
            $links += if ($RepositoryUrl) { "[``$short``]($RepositoryUrl/commit/$($commit.Sha))" } else { "``$short``" }
        }

        if ($links.Count -gt 0) { "- $text ($($links -join ', '))" } else { "- $text" }
    }

    $breaking = @($conventional | Where-Object { $_.IsBreaking })
    if ($breaking.Count -gt 0) {
        $lines.Add('### Breaking changes')
        $lines.Add('')
        foreach ($commit in $breaking) {
            $lines.Add((Format-Entry $commit))
            foreach ($note in $commit.BreakingNotes) { $lines.Add("  - $note") }
        }
        $lines.Add('')
    }

    foreach ($type in $script:ChangelogSections.Keys) {
        $inSection = @($conventional | Where-Object { $_.Type -eq $type })
        if ($inSection.Count -eq 0) { continue }

        $lines.Add("### $($script:ChangelogSections[$type])")
        $lines.Add('')
        foreach ($commit in $inSection) { $lines.Add((Format-Entry $commit)) }
        $lines.Add('')
    }

    if ($lines.Count -eq 0) {
        $lines.Add('No user-facing changes.')
        $lines.Add('')
    }

    if ($PreviousTag -and $RepositoryUrl) {
        $lines.Add("**Full changelog**: [$PreviousTag...v$Version]($RepositoryUrl/compare/$PreviousTag...v$Version)")
        $lines.Add('')
    }

    ($lines -join "`n").TrimEnd() + "`n"
}

function Set-ProjectVersion {
    <#
    .SYNOPSIS
        Writes the version into the <VersionPrefix> of an MSBuild props file. Returns $true if the file changed.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][string]$Version
    )

    if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "'$Version' is not a major.minor.patch version." }

    $full = (Resolve-Path -LiteralPath $Path).Path
    $text = [System.IO.File]::ReadAllText($full)
    if ($text -notmatch '<VersionPrefix>[^<]*</VersionPrefix>') { throw "$Path has no <VersionPrefix> to update." }

    $updated = [regex]::Replace($text, '<VersionPrefix>[^<]*</VersionPrefix>', "<VersionPrefix>$Version</VersionPrefix>")
    if ($updated -ceq $text) { return $false }

    [System.IO.File]::WriteAllText($full, $updated, [System.Text.UTF8Encoding]::new($false))
    $true
}

Export-ModuleMember -Function ConvertFrom-CommitMessage, Get-LastRelease, Get-ReleaseCommits, Get-NextVersion, New-Changelog, Set-ProjectVersion
