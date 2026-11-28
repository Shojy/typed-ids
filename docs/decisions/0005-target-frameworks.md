# 0005: Target frameworks and how they are tested
Status: accepted
Date: 2026-11-28

## Context
The brief asked for `net11.0` plus every supported .NET Standard version. As of 2026-11-28 the supported .NET releases are 10 and 11, since .NET 8 and 9 reached end of support in November 2026. The .NET Standard versions still worth targeting are 2.0, which .NET Framework 4.6.1 and later can use, and 2.1.

## Decision
| Project | Targets |
|---------|---------|
| `TypedIds` | `net11.0`, `net10.0`, `netstandard2.1`, `netstandard2.0` |
| `TypedIds.Generator` | `netstandard2.0` (required of all analyzers) |
| `TypedIds.EfCore` | `net11.0`, `net10.0` |

`TypedIds.EfCore` has no .NET Standard target because no supported EF Core release has one. EF Core 10 targets `net10.0` and EF Core 11 targets `net11.0`, so the package references the EF Core version that matches each target framework.

A package for a framework that nothing supports would be untestable, so there is no `net8.0` or `net9.0` target in the library. Those frameworks use the `netstandard2.1` build.

Tests prove that each build works, not just that it compiles:
- `TypedIds.Tests` runs on `net11.0`, `net10.0`, `net8.0` and `net48`. `net8.0` picks the `netstandard2.1` build of the library and `net48` picks the `netstandard2.0` build, so both execute for real.
- `TypedIds.Consumers.NetStandard` is a `netstandard2.0` and `netstandard2.1` project that declares IDs. It has no tests, because compiling the generated code there with warnings as errors is the test.
- `TypedIds.Generator.Tests` compiles generated code as C# 8.
- `TypedIds.EfCore.Tests` runs on `net11.0` and `net10.0`, against EF Core 11 and 10.

## Consequences
- Easier: a clear answer to "what do I get on framework X". The library is available to any project from .NET Framework 4.6.1 up.
- Harder: the library avoids APIs only newer frameworks have, or hides them behind `#if`. For example it generates UUIDv7 itself, so behaviour is the same everywhere.
- The `net48` test target only builds on Windows. The project file adds it conditionally.
