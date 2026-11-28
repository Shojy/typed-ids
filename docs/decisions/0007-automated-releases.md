# 0007: Automated releases
Status: accepted
Date: 2026-11-28

## Context
Releases should need no manual version numbers, and no long-lived NuGet API key. The version has to follow semantic versioning and come from the Conventional Commits already used for every commit message. The repository is solo, with pull requests, and packages go to nuget.org.

`TypedIds` is already a package on nuget.org, so the packages need other names.

## Decision
**Package names.** `Shojy.TypedIds` and `Shojy.TypedIds.EfCore`. Only the package id changes. Assemblies and namespaces stay `TypedIds`.

**Versions come from commits.** The next version is worked out from the Conventional Commits since the last `v<major>.<minor>.<patch>` tag. `feat` is minor, `fix` and `perf` are patch, a breaking change is major. Other types cause no release. The first release is `1.0.0`. A `Release-As:` footer overrides the result. The rules are in PowerShell with tests, not in a third-party tool.

**One trigger.** The release workflow runs on every push to `main` and releases only if the commit is the merge of a pull request, and only if `main` has not moved since. `workflow_dispatch` allows a manual run from `main`. A newer commit's own run starts from the same last tag, so a run that steps aside loses nothing.

**Tests first, shared with pull requests.** `ci.yml` builds and tests on Ubuntu and Windows, because the `net48` test target only runs on Windows. The release workflow calls it as a reusable workflow, so pull requests and releases run the same checks.

**Order of a release.** Pack, prepare a *draft* GitHub release, check `main` again, publish to NuGet, stamp the version and tag it, publish the release. The draft means nothing public exists until the tag does, and the tag has to sit on the commit that stamps the version. The version is stamped into `VersionPrefix` only after the publish has succeeded, as a commit named `chore(release): vX.Y.Z [skip ci]` with an annotated tag. The commit is made even when the file already holds the version, so each release has its own commit.

**Trusted Publishing.** `NuGet/login` trades the run's OIDC identity for a temporary key. No API key is stored. Only the nuget.org username is, as the secret `NUGET_USER`. The policy names the workflow file `release.yml`, so the publish step has to stay in that file.

**Rerunning is safe.** `dotnet nuget push --skip-duplicate`, replacing a stale draft, and skipping the stamp when the tag already exists mean a failed run can be repeated.

## Consequences
- Easier: releasing is merging. No secrets to rotate, and the version cannot be forgotten or mistyped.
- Harder: a pull request's title is now significant. With squash merging it is the commit message, so a title that is not a Conventional Commit releases nothing. The run summary lists such commits.
- Harder: the version commit is pushed to `main` by the workflow, so a protected `main` must let GitHub Actions bypass the pull request rule.
- A merge during the minutes a release takes makes that run stand aside. The next run releases everything. A failure between the NuGet push and the tag push is possible but needs `main` to move in a window of seconds, and `docs/releasing.md` says how to recover.
- The version logic is code that has to be maintained. It is a few hundred lines of PowerShell, with Pester tests that run on every pull request.
