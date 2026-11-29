# Architecture

## Projects

| Project | Targets | Role |
|---------|---------|------|
| `src\TypedIds` | `net11.0`, `net10.0`, `netstandard2.1`, `netstandard2.0` | The attribute, the interfaces, ID generation, text codecs, the `System.Text.Json` converter and the `TypeConverter`. The generator is packed inside it |
| `src\TypedIds.Generator` | `netstandard2.0` | The incremental source generator. Not referenced as a library |
| `src\TypedIds.EfCore` | `net11.0`, `net10.0` | EF Core converters, key generation and registration |

See [ADR 0001](decisions/0001-generator-is-a-separate-project.md) for why the generator is its own project, and [ADR 0005](decisions/0005-target-frameworks.md) for the target frameworks.

## How the pieces fit

```mermaid
flowchart LR
    A["Your partial struct or<br/>sealed class<br/>[TypedId(...)]"] --> G["TypedIds.Generator<br/>(analyzer)"]
    G --> P["Generated half:<br/>Value, New, Parse, ToString,<br/>equality, ordering"]
    P --> S["TypedIdSupport<br/>generation and text codecs"]
    P --> J["TypedIdJsonConverter&lt;T&gt;"]
    P --> C["TypedIdTypeConverter&lt;T&gt;"]
    P --> W["ITypedId&lt;T&gt; witness members"]
    W --> J
    W --> C
    W --> E["TypedIds.EfCore<br/>converters, selector, key convention"]
```

The generator writes small, direct code. The logic that is the same for every ID (generating UUIDv7 values, encoding base 32, validating Nano IDs) lives in `TypedIdSupport` in the runtime library, so it is written, tested and fixed once.

## Generator

`TypedIdGenerator` uses `ForAttributeWithMetadataName`, so Roslyn only runs it for types that carry the attribute. The parse step produces a `ParseResult`: plain data with no symbols, so equal results let the pipeline skip regeneration. `Emitter` turns the model into source.

The generated code has to compile for every consumer, so the parse step checks what the consumer's compilation can use before the emitter writes it:

| Check | Effect |
|-------|--------|
| C# older than 8 | TID007 error, no output |
| C# older than 11, or no `IParsable<T>` | `IParsable<T>` is not implemented |
| `JsonConverterAttribute` not accessible | The converter attribute is not written |
| `TypeConverterAttribute` not accessible | The type converter attribute is not written |
| The ID already has `[JsonConverter]` or `[TypeConverter]` | That attribute is not written again |
| `DisableTypeConverter = true` on `[TypedId]` | The type converter attribute is not written |
| `NotNullWhenAttribute` not accessible | The attribute is left off `TryParse` |

A type is only used if it is *accessible*, not merely found. A polyfill that is internal to another assembly is not.

The test suite compiles the output as C# 8, and compiles real projects for `netstandard2.0` and `netstandard2.1` with warnings as errors (`tests\TypedIds.Consumers.NetStandard`).

## Reaching generated code from generic code

Generic infrastructure needs to create and parse IDs without knowing the type. `static abstract` members would do it, but `netstandard2.0` has none. `ITypedId<TSelf>` instead has two instance members that ignore their state, and generic code calls them on a *witness* from `TypedIdSupport.GetWitness<T>()`.

- A struct is its own witness: `default`.
- A class registers its `Empty` instance as the witness from a static initialiser. `GetWitness` runs that initialiser if it has not run yet.

See [ADR 0003](decisions/0003-witness-pattern.md) for why a witness, and [ADR 0006](decisions/0006-reference-type-ids.md) for how it is obtained.

## EF Core

EF Core only discovers a property of a custom type, such as a foreign key, if it already knows how to map the type. So the integration works at the type-mapping level rather than per property:

1. `UseTypedIds()` adds an options extension that registers services in EF's internal provider.
2. `TypedIdValueConverterSelector` decorates the registered `IValueConverterSelector`. For a typed ID it offers the raw-value converter and the prefixed-string converter, with the configured one first. Everything else goes to the original selector.
3. `TypedIdKeyConvention` runs when the model is finalised and attaches `TypedIdValueGenerator<T>` to single-column primary keys of ID types.

See [ADR 0004](decisions/0004-efcore-integration.md).

## Known limits

- The `System.Text.Json` source generator cannot see the converter attribute written by this generator. An ID used in a source-generated context carries `[JsonConverter]` itself, and for a class this is required. See [usage.md](usage.md) and [ADR 0006](decisions/0006-reference-type-ids.md).
- Generic typed IDs are not supported.
- Only SQLite has been tested with EF Core.
