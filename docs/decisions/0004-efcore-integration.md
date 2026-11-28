# 0004: EF Core integration
Status: accepted
Date: 2026-11-28

## Context
The brief asked for EF Core converters and "DI code to register them" in a separate project.

EF Core can be given a converter per property, or per type through `ConfigureConventions`. Both need the type to be known up front. A model-finalising convention is too late: EF only discovers a property of an unknown struct type, such as a foreign key, if it can already map that type. A prototype that used a model-finalising convention failed with "The property 'Order.UserId' could not be mapped".

## Decision
- **Registration.** `UseTypedIds()` adds an `IDbContextOptionsExtension`, which registers services in EF's internal provider. `AddEntityFrameworkTypedIds()` does the same for applications that supply their own internal service provider. The two can both be called.
- **Mapping.** An `IValueConverterSelector` decorator tells EF how to convert every typed ID. It maps the type everywhere, with no per-type or per-assembly list, and it makes foreign keys and nullable properties work. It wraps the selector registered before it, so a provider's own selector is not lost.
- **Storage.** The default column holds the raw value: a `Guid` for UUID and ULID, a string for Nano ID. That keeps columns compact, and matches the brief's wish that the prefixed text is the non-database form. `TypedIdStorage.PrefixedString` stores the prefixed text instead, for the whole model (`options.Storage`) or one property (`HasTypedIdStorage`). `HasConversion<string>()` also gives the prefixed form.
- **Keys.** A model-finalising convention attaches a generator to single-column primary keys of ID types and marks them generated on add. It skips keys that are also foreign keys, and keys that were explicitly configured as `ValueGeneratedNever()`, because EF runs an attached generator even when the key says never.
- **Converters** are built from expression trees over the ID's public `Value` property and constructor, so they do not box.

## Consequences
- Easier: one call, no per-entity configuration.
- Harder: the decorator is registered when the options extension is applied. If `UseTypedIds()` runs before the provider, a custom converter selector from that provider is not wrapped. The documentation says to call it after the provider.
- Only SQLite is tested. Any provider that maps `Guid` and `string` should work.
