# TypedIds docs

Strongly typed IDs for .NET, written as a Roslyn source generator.

| Document | What it covers |
|----------|----------------|
| [usage.md](usage.md) | Installing, declaring IDs, JSON, ASP.NET Core, EF Core, diagnostics |
| [releasing.md](releasing.md) | How releases and versions work, and the one-time setup for GitHub and nuget.org |
| [architecture.md](architecture.md) | The projects, how the generated code reaches generic code, and the known limits |
| [spec/id-formats.md](spec/id-formats.md) | Exact text, parsing, ordering and empty-value rules for every backing type |
| [decisions/](decisions/) | Why things are the way they are |

## Decisions

| ADR | Title |
|-----|-------|
| [0001](decisions/0001-generator-is-a-separate-project.md) | The generator is a third project |
| [0002](decisions/0002-id-text-formats.md) | ID text formats and backing types |
| [0003](decisions/0003-witness-pattern.md) | Generic code reaches generated code through a witness, not static abstract members (superseded by 0006) |
| [0004](decisions/0004-efcore-integration.md) | EF Core integration |
| [0005](decisions/0005-target-frameworks.md) | Target frameworks and how they are tested |
| [0006](decisions/0006-reference-type-ids.md) | Typed IDs as classes and record classes |
| [0007](decisions/0007-automated-releases.md) | Automated releases |
| [0008](decisions/0008-type-converter.md) | A TypeConverter on every ID |
