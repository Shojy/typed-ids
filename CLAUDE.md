# TypedIds

Strongly typed IDs for .NET, written as a Roslyn incremental source generator. Put `[TypedId("usr_", BackingTypes.UUIDv7)]` on a partial `struct` or `record struct`, or on a sealed partial `class` or `record`, and the generator writes the rest.

Inherits `D:\CLAUDE.md`. This file wins if they conflict.

## Layout
- `TypedIds.slnx`: the solution.
- `src\TypedIds`: runtime library. Attribute, `BackingTypes`, interfaces, ID generation and text codecs, and the `System.Text.Json` converters. Ships the generator inside its package.
- `src\TypedIds.Generator`: the source generator. `netstandard2.0` analyzer, never referenced as a normal library.
- `src\TypedIds.EfCore`: EF Core value converters, key generation and the `UseTypedIds()` registration.
- `tests\`: one test project per `src` project. `tests\scripts` holds the Pester tests for the release scripts.
- `.github\workflows`: `ci.yml` (pull requests, and called by the release) and `release.yml` (merges to `main`). `.github\scripts`: the version and changelog logic they use.
- `docs\`: architecture, decisions (ADRs), specs. Start at `docs\README.md`.

## Build and test
- `dotnet build TypedIds.slnx`
- `dotnet test TypedIds.slnx`
- Targets: `src\TypedIds` is `net11.0;net10.0;netstandard2.1;netstandard2.0`. `src\TypedIds.EfCore` is `net11.0;net10.0` because no supported EF Core release targets .NET Standard.
- `tests\TypedIds.Tests` also runs on `net8.0` and `net48` so the .NET Standard builds of the library are exercised at runtime.
- `Invoke-Pester tests/scripts` tests the release scripts. It needs Pester 5 or later, and Windows PowerShell's built-in Pester is version 3.
- Warnings are errors. Fix them, do not suppress them.

## Conventions
- UK English in code comments, docs, messages and commit messages.
- Generated code must compile for every consumer target framework down to `netstandard2.0` and C# 8. Detect what the consumer's compilation offers, do not assume it.
- Generic infrastructure (JSON converters, EF converters) must work on `netstandard2.0`, so it cannot use static abstract members. Use the witness pattern described in `docs\decisions\0003-witness-pattern.md`, and see `docs\decisions\0006-reference-type-ids.md` for how a class provides its witness.
- A typed ID may be a struct or a sealed class. Code that handles IDs generically must work for both, so never assume `default(T)` is a usable instance or that a value cannot be `null`.
- `Debug` builds can fail with a locked `TypedIds.Generator.dll` while an editor's language server has it open. Build with `-c Release` rather than stopping the editor.
- Every public type has XML documentation.
- Decisions that took thought get an ADR in `docs\decisions\`.
- Commit messages and pull request titles decide the version number. `feat` is a minor release, `fix` and `perf` are patches, `!` or a `BREAKING CHANGE:` footer is a major release, and everything else releases nothing. Write them with care. See `docs\releasing.md`.
- Never edit `VersionPrefix` in `Directory.Build.props`. The release workflow stamps it after it publishes.
- The NuGet package ids are `Shojy.TypedIds` and `Shojy.TypedIds.EfCore`. The assemblies and namespaces are `TypedIds`.

## Git
- Commit as you go: after each working feature or confirmed fix, not in one lump at the end.
- One logical change per commit. Build and tests pass first.
- Use Conventional Commits as the standard for writing commit messages. Spec at [https://www.conventionalcommits.org/en/v1.0.0/]
- Messages: imperative mood, UK English, summary line under 72 characters, body only for the why.
- Never push, force-push, amend published commits, or rewrite history unless I ask.
- Never commit secrets: .env, credentials, keys, certificates. Check git status first.
- A repo with no remote has no backup. Say so before any rebase, reset or branch deletion.
- Branching rules and examples: `D:\.claude\docs\git-and-worktrees.md`
- Solo repo with no remote: committing on `main` is fine.

## Worktrees
- Use a worktree for parallel or risky work, not routine edits.
- Location: `D:\scratch\worktrees\<project>\<branch-slug>`. Never inside a project folder.
- Remove it once merged (git worktree remove, then prune).
