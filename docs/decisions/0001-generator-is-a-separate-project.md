# 0001: The generator is a third project
Status: accepted
Date: 2026-11-28

## Context
The brief asked for two projects: `TypedIds` (the main implementation) and `TypedIds.EfCore`. It also asked for the implementation to be a source generator.

A Roslyn generator loads into the compiler. It has to be its own assembly, targeting `netstandard2.0`, with a reference to `Microsoft.CodeAnalysis`. The runtime library has to target `net11.0`, `net10.0` and both .NET Standard versions, and must not depend on Roslyn. One assembly cannot be both.

## Decision
Add `src\TypedIds.Generator`. It is not packed as a package of its own. `TypedIds.csproj` builds it and includes `TypedIds.Generator.dll` under `analyzers/dotnet/cs` in the `TypedIds` package. Consumers reference `TypedIds` and get the generator with it.

So there are still two packages, `TypedIds` and `TypedIds.EfCore`, as the brief intended. The third project is an implementation detail.

## Consequences
- Easier: one package to install, and the runtime library stays free of Roslyn.
- Harder: projects in this repository that use the generator through a project reference must also reference the generator as an analyzer (`OutputItemType="Analyzer"`), because analyzers do not flow through project references. The test projects do this.
