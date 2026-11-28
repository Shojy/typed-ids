# Releasing

Releases are automatic. Merge a pull request into `main` and, if it holds a change worth releasing, the release workflow works out the version, publishes to nuget.org and creates the GitHub release. Nobody edits a version number.

Two workflows do the work:

| Workflow | Runs when | Does |
|----------|-----------|------|
| `.github/workflows/ci.yml` | A pull request into `main` | Builds and tests on Ubuntu and Windows, and runs the tests of the release scripts |
| `.github/workflows/release.yml` | A push to `main`, or by hand | Calls `ci.yml`, then releases if it should |

## What a release does

```mermaid
flowchart TD
    A["Push to main"] --> B["Build and test<br/>Ubuntu and Windows"]
    B --> C{"Merge of a pull request,<br/>and main not moved?"}
    C -- no --> Z["Stop. The tests ran,<br/>nothing is released"]
    C -- yes --> D["Read the commits since<br/>the last v-tag"]
    D --> E{"Any feat, fix, perf<br/>or breaking change?"}
    E -- no --> Z
    E -- yes --> F["Pack with the next version"]
    F --> G["Prepare a draft GitHub release:<br/>changelog and packages"]
    G --> H{"main still at<br/>this commit?"}
    H -- no --> Y["Delete the draft.<br/>The newer run releases"]
    H -- yes --> I["Publish to nuget.org<br/>(Trusted Publishing)"]
    I --> J["Stamp the version, commit,<br/>tag vX.Y.Z, push to main"]
    J --> K["Publish the GitHub release"]
```

The version is stamped into the repository only after NuGet has accepted the packages. The tag and the release appear then too. If anything fails before that point, the repository is untouched and nothing public is left behind except possibly a draft release that nobody else can see.

## Versions

The version comes from the [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) since the last release tag (`v1.2.3`), and follows [semantic versioning](https://semver.org/).

| Commit | Release |
|--------|---------|
| `feat: ...` | Minor: 1.2.3 becomes 1.3.0 |
| `fix: ...` or `perf: ...` | Patch: 1.2.3 becomes 1.2.4 |
| `feat!: ...`, or any commit with a `BREAKING CHANGE:` footer | Major: 1.2.3 becomes 2.0.0 |
| `docs`, `chore`, `refactor`, `test`, `build`, `ci`, `style` | No release |
| Anything that is not a Conventional Commit | No release, and it is listed in the run summary |

- The biggest change wins. A `fix` and a `feat` together make a minor release.
- The first release is **1.0.0**, whatever the commits are.
- A commit with a `Release-As: 2.0.0` footer sets the version outright. It has to be higher than the last release. Use it to skip ahead.
- `refactor`, `docs` and the like still appear in the release notes of the next release, under their own headings. `chore` and `style` do not.

So a pull request needs a Conventional Commit message to count. With squash merging, GitHub uses the pull request title, so **write the title as a Conventional Commit**: `feat(efcore): support composite keys`. A title such as "Updates" merges fine and releases nothing.

### Where the version lives

`VersionPrefix` in the root `Directory.Build.props` holds the last released version, and the release workflow is the only thing that changes it. Packs in the workflow pass the new version on the command line, so the file is only updated once the release has succeeded. Do not edit it by hand.

Every release has a commit named `chore(release): v1.2.3 [skip ci]` and an annotated tag `v1.2.3`. The first release's commit is empty, because the file already says 1.0.0.

## The release notes

The GitHub release body is generated from the same commits: breaking changes first, then features, bug fixes, performance, refactoring, documentation, tests, build and CI, with links to the pull requests and commits, and a link to the comparison with the previous release.

To see what the next release would be without releasing anything, run this from a checkout with full history:

```powershell
./.github/scripts/plan-release.ps1 -NotesPath ../notes.md
```

## One-time setup

### On GitHub

1. Push the repository and make `main` the default branch.
2. Add a repository secret named `NUGET_USER`: your nuget.org **username**, which is the profile name, not your email address.
3. If `main` is protected by a rule or ruleset, let the release workflow push to it. It pushes the version commit and the tag as `github-actions[bot]`, so add GitHub Actions to the bypass list of the rule that requires pull requests. Without this, the push fails after NuGet has already published.
4. Require these checks on pull requests: `Build and test (ubuntu-latest)`, `Build and test (windows-latest)` and `Test the release scripts`.
5. Squash merging with the pull request title as the commit message keeps the history in Conventional Commit form.

### On nuget.org

Create a Trusted Publishing policy: sign in, open your username menu, choose **Trusted Publishing**, and add a policy with:

| Field | Value |
|-------|-------|
| Repository Owner | The GitHub user or organisation that owns the repository |
| Repository | The repository name |
| Workflow File | `release.yml` (the file name only) |
| Environment | Leave empty. The workflow does not use a GitHub environment |

Under scopes, allow publishing **new packages** as well as new versions, and cover both package IDs, for example with the pattern `Shojy.TypedIds*`. The first release has to be allowed to create the packages.

Two things from the NuGet documentation worth knowing: the temporary API key lasts an hour, which is why the workflow asks for it just before pushing, and a policy for a private repository is only temporarily active for seven days until the first successful publish makes it permanent.

The packages are `Shojy.TypedIds` and `Shojy.TypedIds.EfCore`. The name `TypedIds` is already taken on nuget.org.

## When something goes wrong

| What happened | What it means | What to do |
|---------------|---------------|------------|
| Tests failed | Nothing was released | Fix it and merge again |
| A merge only had docs or chores | No release is due | Nothing. It is in the run summary |
| The run says *main has already moved on* | A later merge is queued and will release these changes too | Nothing |
| NuGet login or push failed | A draft GitHub release exists. Nothing is published, stamped or tagged | Fix the setup, then re-run the workflow from `main` with **Run workflow**. A re-run replaces the draft and skips packages NuGet already has |
| The push of the version commit failed after NuGet accepted the packages | The packages are out but the version is not stamped or tagged. Usually `main` is protected, or moved in the seconds after the last check | Fix the cause. Then tag by hand: check out the commit that was released, set `VersionPrefix`, commit as `chore(release): vX.Y.Z [skip ci]`, tag `vX.Y.Z` and push both. Publish the draft release |
| The GitHub release is still a draft | The final step failed after the tag was pushed | Publish the draft from the Releases page |

## The scripts

The logic that decides versions and writes the notes is PowerShell in `.github/scripts`, so it can be tested without GitHub:

| File | Purpose |
|------|---------|
| `Release.psm1` | Reads commits, picks the next version, writes the notes, stamps `VersionPrefix` |
| `plan-release.ps1` | Runs those and sets the step outputs the workflow uses |
| `tests/scripts/Release.Tests.ps1` | Pester tests, using throwaway git repositories |

```powershell
Invoke-Pester tests/scripts
```

These need Pester 5 or later. `ci.yml` installs it if the runner does not have it.
