#Requires -Version 7.0
# Pester tests for .github/scripts. Run with:  Invoke-Pester tests/scripts

BeforeAll {
    $script:Scripts = Resolve-Path (Join-Path $PSScriptRoot '../../.github/scripts')
    Import-Module (Join-Path $script:Scripts 'Release.psm1') -Force

    function New-TestRepository {
        $path = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $path | Out-Null
        git -C $path init -q -b main
        git -C $path config user.name 'Test'
        git -C $path config user.email 'test@example.com'
        git -C $path config commit.gpgsign false
        git -C $path config tag.gpgsign false
        $path
    }

    function Add-TestCommit([string]$Path, [string]$Message) {
        git -C $Path commit -q --allow-empty -m $Message
    }

    function Get-Commits([string[]]$Subjects) {
        @($Subjects | ForEach-Object { ConvertFrom-CommitMessage -Subject $_ })
    }
}

Describe 'ConvertFrom-CommitMessage' {
    It 'reads type, scope and description' {
        $commit = ConvertFrom-CommitMessage -Subject 'fix(parser): handle empty input'

        $commit.IsConventional | Should -BeTrue
        $commit.Type | Should -Be 'fix'
        $commit.Scope | Should -Be 'parser'
        $commit.Description | Should -Be 'handle empty input'
        $commit.IsBreaking | Should -BeFalse
    }

    It 'treats the type as case-insensitive' {
        (ConvertFrom-CommitMessage -Subject 'FEAT: add x').Type | Should -Be 'feat'
    }

    It 'reads a bang as a breaking change, with or without a scope' -ForEach @(
        @{ Subject = 'feat!: drop a target' }
        @{ Subject = 'feat(api)!: rename a method' }
    ) {
        (ConvertFrom-CommitMessage -Subject $Subject).IsBreaking | Should -BeTrue
    }

    It 'reads a BREAKING CHANGE footer, including one that runs over several lines' -ForEach @(
        @{ Token = 'BREAKING CHANGE' }
        @{ Token = 'BREAKING-CHANGE' }
    ) {
        $body = "Why we did it.`n`n${Token}: Value is now a string`nand not a number`n`nRefs: #4"

        $commit = ConvertFrom-CommitMessage -Subject 'refactor: change Value' -Body $body

        $commit.IsBreaking | Should -BeTrue
        $commit.BreakingNotes | Should -Be @('Value is now a string and not a number')
    }

    It 'does not call a commit breaking just because it mentions breaking changes in prose' {
        $commit = ConvertFrom-CommitMessage -Subject 'docs: explain breaking change rules' -Body 'This is about BREAKING CHANGE footers.'

        $commit.IsBreaking | Should -BeFalse
    }

    It 'takes the pull request number off a squash merge subject' {
        $commit = ConvertFrom-CommitMessage -Subject 'feat: add x (#12)'

        $commit.Description | Should -Be 'add x'
        $commit.PullRequest | Should -Be 12
    }

    It 'does not call anything else a Conventional Commit' -ForEach @(
        @{ Subject = 'Update README' }
        @{ Subject = 'Merge pull request #3 from a/b' }
        @{ Subject = 'feat:no space' }
        @{ Subject = 'feat add x' }
        @{ Subject = 'feat: ' }
    ) {
        (ConvertFrom-CommitMessage -Subject $Subject).IsConventional | Should -BeFalse
    }

    It 'never lets a non-conventional commit be breaking' {
        $commit = ConvertFrom-CommitMessage -Subject 'Big rewrite' -Body 'BREAKING CHANGE: everything'

        $commit.IsBreaking | Should -BeFalse
    }

    It 'reads a Release-As footer' -ForEach @(
        @{ Footer = 'Release-As: 1.0.0'; Expected = '1.0.0' }
        @{ Footer = 'Release-As: v2.3.4'; Expected = '2.3.4' }
        @{ Footer = 'release-as: 0.9.0'; Expected = '0.9.0' }
    ) {
        (ConvertFrom-CommitMessage -Subject 'chore: go stable' -Body "Notes`n`n$Footer").ReleaseAs | Should -Be $Expected
    }

    It 'has no Release-As when there is no footer' {
        (ConvertFrom-CommitMessage -Subject 'feat: x').ReleaseAs | Should -BeNullOrEmpty
    }
}

Describe 'Get-NextVersion' {
    It 'asks for <Expected> after <Last> when the commits are <Subjects>' -ForEach @(
        # The first release is always 1.0.0, whatever the commits are.
        @{ Last = ''; Subjects = @('feat: a'); Expected = '1.0.0'; Bump = 'initial' }
        @{ Last = ''; Subjects = @('fix: a'); Expected = '1.0.0'; Bump = 'initial' }
        @{ Last = ''; Subjects = @('feat!: a'); Expected = '1.0.0'; Bump = 'initial' }
        # After that the usual rules apply.
        @{ Last = '1.0.0'; Subjects = @('fix: a'); Expected = '1.0.1'; Bump = 'patch' }
        @{ Last = '1.0.0'; Subjects = @('feat!: a'); Expected = '2.0.0'; Bump = 'major' }
        @{ Last = '1.2.3'; Subjects = @('fix: a'); Expected = '1.2.4'; Bump = 'patch' }
        @{ Last = '1.2.3'; Subjects = @('perf: a'); Expected = '1.2.4'; Bump = 'patch' }
        @{ Last = '1.2.3'; Subjects = @('feat: a'); Expected = '1.3.0'; Bump = 'minor' }
        @{ Last = '1.2.3'; Subjects = @('feat!: a'); Expected = '2.0.0'; Bump = 'major' }
        @{ Last = '1.2.3'; Subjects = @('fix(x)!: a'); Expected = '2.0.0'; Bump = 'major' }
        @{ Last = '1.2.3'; Subjects = @('fix: a', 'feat: b', 'docs: c'); Expected = '1.3.0'; Bump = 'minor' }
        @{ Last = '1.2.3'; Subjects = @('fix: a', 'feat: b', 'refactor!: c'); Expected = '2.0.0'; Bump = 'major' }
        @{ Last = '1.9.9'; Subjects = @('feat: a'); Expected = '1.10.0'; Bump = 'minor' }
        # A last release below 1.0.0 (a tag made by hand) gets no special treatment: a breaking change is a major release.
        @{ Last = '0.4.1'; Subjects = @('feat!: a'); Expected = '1.0.0'; Bump = 'major' }
        @{ Last = '0.4.1'; Subjects = @('feat: a'); Expected = '0.5.0'; Bump = 'minor' }
        @{ Last = '0.4.1'; Subjects = @('fix: a'); Expected = '0.4.2'; Bump = 'patch' }
    ) {
        $plan = Get-NextVersion -Commits (Get-Commits $Subjects) -LastVersion $Last

        $plan.Version | Should -Be $Expected
        $plan.Bump | Should -Be $Bump
    }

    It 'asks for no release when nothing is a feat, fix, perf or breaking change: <Subjects>' -ForEach @(
        @{ Subjects = @('docs: a') }
        @{ Subjects = @('chore: a', 'ci: b', 'test: c', 'build: d', 'refactor: e', 'style: f') }
        @{ Subjects = @('Update README', 'Merge branch main') }
        @{ Subjects = @() }
    ) {
        Get-NextVersion -Commits (Get-Commits $Subjects) -LastVersion '1.2.3' | Should -BeNullOrEmpty
        Get-NextVersion -Commits (Get-Commits $Subjects) | Should -BeNullOrEmpty
    }

    It 'ignores a feat that is not written as a Conventional Commit' {
        Get-NextVersion -Commits (Get-Commits @('Added feat: a thing')) -LastVersion '1.0.0' | Should -BeNullOrEmpty
    }

    It 'uses the version a Release-As footer gives, whatever the commits ask for' {
        $commits = @(
            ConvertFrom-CommitMessage -Subject 'fix: a'
            ConvertFrom-CommitMessage -Subject 'chore: stable' -Body 'Release-As: 1.0.0'
        )

        $plan = Get-NextVersion -Commits $commits -LastVersion '0.7.2'

        $plan.Version | Should -Be '1.0.0'
        $plan.Bump | Should -Be 'release-as'
    }

    It 'lets Release-As start the very first release anywhere' {
        $commit = ConvertFrom-CommitMessage -Subject 'docs: a' -Body 'Release-As: 3.0.0'

        (Get-NextVersion -Commits @($commit)).Version | Should -Be '3.0.0'
    }

    It 'takes the highest when several commits say Release-As' {
        $commits = @(
            ConvertFrom-CommitMessage -Subject 'chore: a' -Body 'Release-As: 1.1.0'
            ConvertFrom-CommitMessage -Subject 'chore: b' -Body 'Release-As: 1.2.0'
        )

        (Get-NextVersion -Commits $commits -LastVersion '1.0.0').Version | Should -Be '1.2.0'
    }

    It 'refuses a Release-As that is not higher than the last release' -ForEach @(
        @{ Requested = '1.2.3' }
        @{ Requested = '1.0.0' }
    ) {
        $commit = ConvertFrom-CommitMessage -Subject 'chore: a' -Body "Release-As: $Requested"

        { Get-NextVersion -Commits @($commit) -LastVersion '1.2.3' } | Should -Throw '*not higher than the last release*'
    }

    It 'uses the configured initial version' {
        (Get-NextVersion -Commits (Get-Commits @('feat: a')) -InitialVersion '2.0.0').Version | Should -Be '2.0.0'
    }
}

Describe 'Get-LastRelease' {
    It 'is null when there are no release tags' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: a'
        git -C $repo tag 'not-a-release'

        Get-LastRelease -RepositoryPath $repo | Should -BeNullOrEmpty
    }

    It 'finds the highest version, comparing numbers rather than text' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: a'
        foreach ($tag in 'v0.2.0', 'v0.10.0', 'v0.9.0') { git -C $repo tag $tag }

        (Get-LastRelease -RepositoryPath $repo).Tag | Should -Be 'v0.10.0'
        (Get-LastRelease -RepositoryPath $repo).Version | Should -Be ([version]'0.10.0')
    }

    It 'ignores pre-release tags and tags that are not versions' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: a'
        foreach ($tag in 'v1.0.0', 'v2.0.0-beta.1', 'v3', 'release-4.0.0', 'v5.0.0.1') { git -C $repo tag $tag }

        (Get-LastRelease -RepositoryPath $repo).Tag | Should -Be 'v1.0.0'
    }

    It 'ignores a release tag that is not part of this history' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: a'
        git -C $repo tag v1.0.0
        git -C $repo checkout -q -b elsewhere
        Add-TestCommit $repo 'feat: b'
        git -C $repo tag v2.0.0
        git -C $repo checkout -q main

        (Get-LastRelease -RepositoryPath $repo).Tag | Should -Be 'v1.0.0'
    }
}

Describe 'Get-ReleaseCommits' {
    It 'returns every commit, newest first, when there is no tag' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: first'
        Add-TestCommit $repo 'fix: second'

        $commits = @(Get-ReleaseCommits -RepositoryPath $repo)

        $commits.Description | Should -Be @('second', 'first')
        $commits[0].Sha | Should -Match '^[0-9a-f]{40}$'
    }

    It 'returns only the commits after the tag' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: old'
        git -C $repo tag v1.0.0
        Add-TestCommit $repo 'fix: new'

        @(Get-ReleaseCommits -Since 'v1.0.0' -RepositoryPath $repo).Description | Should -Be @('new')
    }

    It 'skips merge commits but keeps the commits that were merged' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'chore: start'
        git -C $repo tag v1.0.0
        git -C $repo checkout -q -b feature
        Add-TestCommit $repo 'feat: on the branch'
        git -C $repo checkout -q main
        Add-TestCommit $repo 'fix: on main'
        git -C $repo merge -q --no-ff feature -m 'Merge pull request #1 from a/feature'

        $descriptions = @(Get-ReleaseCommits -Since 'v1.0.0' -RepositoryPath $repo).Description

        $descriptions | Should -HaveCount 2
        $descriptions | Should -Contain 'on the branch'
        $descriptions | Should -Contain 'on main'
    }

    It 'reads footers from the body of a commit' {
        $repo = New-TestRepository
        git -C $repo commit -q --allow-empty -m 'feat: big change' -m 'BREAKING CHANGE: the API moved'

        $commit = @(Get-ReleaseCommits -RepositoryPath $repo)[0]

        $commit.IsBreaking | Should -BeTrue
        $commit.BreakingNotes | Should -Be @('the API moved')
    }

    It 'returns nothing when there are no new commits' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: a'
        git -C $repo tag v1.0.0

        @(Get-ReleaseCommits -Since 'v1.0.0' -RepositoryPath $repo) | Should -HaveCount 0
    }
}

Describe 'New-Changelog' {
    BeforeAll {
        $script:Commits = @(
            ConvertFrom-CommitMessage -Sha ('a' * 40) -Subject 'feat(json): add dictionary keys (#12)'
            ConvertFrom-CommitMessage -Sha ('b' * 40) -Subject 'fix: reject the wrong prefix'
            ConvertFrom-CommitMessage -Sha ('c' * 40) -Subject 'perf: avoid a boxing'
            ConvertFrom-CommitMessage -Sha ('d' * 40) -Subject 'docs: explain storage'
            ConvertFrom-CommitMessage -Sha ('e' * 40) -Subject 'chore: tidy'
            ConvertFrom-CommitMessage -Sha ('f' * 40) -Subject 'style: format'
            ConvertFrom-CommitMessage -Sha ('1' * 40) -Subject 'Update README'
        )
    }

    It 'groups commits under headings, in a fixed order' {
        $notes = New-Changelog -Commits $script:Commits -Version '1.1.0'

        $headings = [regex]::Matches($notes, '(?m)^### (.+)$') | ForEach-Object { $_.Groups[1].Value }
        $headings | Should -Be @('Features', 'Bug fixes', 'Performance', 'Documentation')
    }

    It 'leaves out chores, style changes and commits that are not Conventional Commits' {
        $notes = New-Changelog -Commits $script:Commits -Version '1.1.0'

        $notes | Should -Not -Match 'tidy'
        $notes | Should -Not -Match 'format'
        $notes | Should -Not -Match 'Update README'
    }

    It 'writes the scope in bold and links the pull request and the commit' {
        $notes = New-Changelog -Commits $script:Commits -Version '1.1.0' -RepositoryUrl 'https://github.com/o/r'

        $notes | Should -Match ([regex]::Escape('- **json:** add dictionary keys ([#12](https://github.com/o/r/pull/12), [`aaaaaaa`](https://github.com/o/r/commit/' + ('a' * 40) + '))'))
        $notes | Should -Match ([regex]::Escape('- reject the wrong prefix ([`bbbbbbb`](https://github.com/o/r/commit/'))
    }

    It 'has no links without a repository url' {
        $notes = New-Changelog -Commits $script:Commits -Version '1.1.0'

        $notes | Should -Not -Match 'https://'
        $notes | Should -Match ([regex]::Escape('- **json:** add dictionary keys (#12, `aaaaaaa`)'))
    }

    It 'ends with a link to the full comparison when there is a previous release' {
        $notes = New-Changelog -Commits $script:Commits -Version '1.1.0' -PreviousTag 'v1.0.0' -RepositoryUrl 'https://github.com/o/r'

        $notes | Should -Match ([regex]::Escape('**Full changelog**: [v1.0.0...v1.1.0](https://github.com/o/r/compare/v1.0.0...v1.1.0)'))
    }

    It 'has no comparison link for the first release' {
        New-Changelog -Commits $script:Commits -Version '0.1.0' -RepositoryUrl 'https://github.com/o/r' | Should -Not -Match 'Full changelog'
    }

    It 'puts breaking changes first and includes their notes' {
        $commits = @(
            ConvertFrom-CommitMessage -Subject 'feat: small thing'
            ConvertFrom-CommitMessage -Subject 'refactor: change Value' -Body 'BREAKING CHANGE: Value is now a string'
        )

        $notes = New-Changelog -Commits $commits -Version '2.0.0'

        ($notes -split "`n")[0] | Should -Be '### Breaking changes'
        $notes | Should -Match ([regex]::Escape('  - Value is now a string'))
    }

    It 'says so when there is nothing to list' {
        New-Changelog -Commits (Get-Commits @('chore: a')) -Version '1.0.1' | Should -Match 'No user-facing changes'
    }

    It 'ends with exactly one newline' {
        $notes = New-Changelog -Commits $script:Commits -Version '1.1.0'

        $notes | Should -Match '[^\n]\n$'
    }
}

Describe 'Set-ProjectVersion' {
    It 'writes the version into VersionPrefix and leaves the rest alone' {
        $path = Join-Path $TestDrive 'a.props'
        [IO.File]::WriteAllText($path, "<Project>`n  <PropertyGroup>`n    <VersionPrefix>0.1.0</VersionPrefix>`n    <Other>x</Other>`n  </PropertyGroup>`n</Project>`n")

        Set-ProjectVersion -Path $path -Version '1.4.2' | Should -BeTrue

        [IO.File]::ReadAllText($path) | Should -Be "<Project>`n  <PropertyGroup>`n    <VersionPrefix>1.4.2</VersionPrefix>`n    <Other>x</Other>`n  </PropertyGroup>`n</Project>`n"
    }

    It 'keeps Windows line endings' {
        $path = Join-Path $TestDrive 'crlf.props'
        [IO.File]::WriteAllText($path, "<Project>`r`n  <VersionPrefix>0.1.0</VersionPrefix>`r`n</Project>`r`n")

        Set-ProjectVersion -Path $path -Version '0.2.0' | Out-Null

        [IO.File]::ReadAllText($path) | Should -Be "<Project>`r`n  <VersionPrefix>0.2.0</VersionPrefix>`r`n</Project>`r`n"
    }

    It 'reports no change when the version is already there' {
        $path = Join-Path $TestDrive 'same.props'
        [IO.File]::WriteAllText($path, '<Project><VersionPrefix>1.0.0</VersionPrefix></Project>')

        Set-ProjectVersion -Path $path -Version '1.0.0' | Should -BeFalse
    }

    It 'writes no byte order mark' {
        $path = Join-Path $TestDrive 'bom.props'
        [IO.File]::WriteAllText($path, '<Project><VersionPrefix>1.0.0</VersionPrefix></Project>')

        Set-ProjectVersion -Path $path -Version '1.0.1' | Out-Null

        [IO.File]::ReadAllBytes($path)[0] | Should -Be ([byte][char]'<')
    }

    It 'fails when there is no VersionPrefix to update' {
        $path = Join-Path $TestDrive 'none.props'
        [IO.File]::WriteAllText($path, '<Project></Project>')

        { Set-ProjectVersion -Path $path -Version '1.0.0' } | Should -Throw '*no <VersionPrefix>*'
    }

    It 'refuses a version that is not major.minor.patch' -ForEach @(
        @{ Version = '1.0' }
        @{ Version = '1.0.0-beta' }
        @{ Version = 'v1.0.0' }
        @{ Version = '' }
    ) {
        $path = Join-Path $TestDrive 'bad.props'
        [IO.File]::WriteAllText($path, '<Project><VersionPrefix>1.0.0</VersionPrefix></Project>')

        { Set-ProjectVersion -Path $path -Version $Version } | Should -Throw
    }

    It 'updates the real Directory.Build.props, which has a VersionPrefix' {
        $real = Join-Path $script:Scripts '../../Directory.Build.props'
        $copy = Join-Path $TestDrive 'real.props'
        Copy-Item $real $copy

        Set-ProjectVersion -Path $copy -Version '9.8.7' | Should -BeTrue

        [IO.File]::ReadAllText($copy) | Should -Match '<VersionPrefix>9\.8\.7</VersionPrefix>'
    }
}

Describe 'plan-release.ps1' {
    BeforeAll {
        function Get-ActionOutputs {
            $values = @{}
            foreach ($line in (Get-Content $script:Output | Where-Object { $_ })) {
                $name, $value = $line -split '=', 2
                $values[$name] = $value
            }
            $values
        }
    }

    BeforeEach {
        $script:Output = Join-Path $TestDrive 'github-output.txt'
        $script:Summary = Join-Path $TestDrive 'github-summary.md'
        Set-Content $script:Output ''
        Set-Content $script:Summary ''
        $env:GITHUB_OUTPUT = $script:Output
        $env:GITHUB_STEP_SUMMARY = $script:Summary
    }

    AfterEach {
        Remove-Item Env:GITHUB_OUTPUT, Env:GITHUB_STEP_SUMMARY -ErrorAction SilentlyContinue
    }

    It 'plans the first release as 1.0.0 and writes the notes' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: first thing'
        Add-TestCommit $repo 'fix: second thing'

        & (Join-Path $script:Scripts 'plan-release.ps1') -RepositoryPath $repo -RepositoryUrl 'https://github.com/o/r'

        $out = Get-ActionOutputs
        $out['release'] | Should -Be 'true'
        $out['version'] | Should -Be '1.0.0'
        $out['tag'] | Should -Be 'v1.0.0'
        $out['previous-tag'] | Should -Be ''
        $out['bump'] | Should -Be 'initial'
        $notes = Get-Content (Join-Path $repo 'release-notes.md') -Raw
        $notes | Should -Match '### Features'
        $notes | Should -Match 'first thing'
        $notes | Should -Match '### Bug fixes'
    }

    It 'plans the next patch release from the last tag' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: first thing'
        git -C $repo tag v1.0.0
        Add-TestCommit $repo 'fix: a bug'

        & (Join-Path $script:Scripts 'plan-release.ps1') -RepositoryPath $repo -RepositoryUrl 'https://github.com/o/r'

        $out = Get-ActionOutputs
        $out['version'] | Should -Be '1.0.1'
        $out['previous-tag'] | Should -Be 'v1.0.0'
        $out['bump'] | Should -Be 'patch'
        (Get-Content (Join-Path $repo 'release-notes.md') -Raw) | Should -Match ([regex]::Escape('compare/v1.0.0...v1.0.1'))
        (Get-Content (Join-Path $repo 'release-notes.md') -Raw) | Should -Not -Match 'first thing'
    }

    It 'plans no release when only docs and chores have changed' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: first thing'
        git -C $repo tag v1.0.0
        Add-TestCommit $repo 'docs: reword'
        Add-TestCommit $repo 'chore(release): v1.0.0 [skip ci]'

        & (Join-Path $script:Scripts 'plan-release.ps1') -RepositoryPath $repo

        (Get-ActionOutputs)['release'] | Should -Be 'false'
        Test-Path (Join-Path $repo 'release-notes.md') | Should -BeFalse
    }

    It 'lists commits that are not Conventional Commits in the job summary' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'Fixed the thing'
        Add-TestCommit $repo 'feat: a real one'

        & (Join-Path $script:Scripts 'plan-release.ps1') -RepositoryPath $repo

        $summary = Get-Content $script:Summary -Raw
        $summary | Should -Match 'Not Conventional Commits'
        $summary | Should -Match 'Fixed the thing'
    }

    It 'prints instead of writing outputs when it is not running in GitHub Actions' {
        $repo = New-TestRepository
        Add-TestCommit $repo 'feat: a'
        Remove-Item Env:GITHUB_OUTPUT, Env:GITHUB_STEP_SUMMARY

        $printed = & (Join-Path $script:Scripts 'plan-release.ps1') -RepositoryPath $repo 6>&1 | Out-String

        $printed | Should -Match 'version=1.0.0'
    }
}
