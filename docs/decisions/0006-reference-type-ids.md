# 0006: Typed IDs as classes and record classes
Status: accepted
Date: 2026-11-28

Supersedes [0003](0003-witness-pattern.md) in how the witness is obtained. The choice 0003 made, a witness instead of static abstract members, stands.

## Context
IDs started out as `struct` and `record struct`. Some code bases want `record` or `class` IDs, for example because they already use reference types throughout, or want an ID to be usable where an `object` is expected without boxing.

Three things in the original design assumed a struct:
- Generic code called the witness members on `default(TSelf)`. For a class that is `null`.
- `ITypedId<TSelf>` and the converters were constrained to `struct`.
- Nothing said what "no ID" means. For a struct it is `default`.

## Decision
**Declarations.** A typed ID may be a `partial struct`, `partial record struct`, `sealed partial class` or `sealed partial record`. A class that is not sealed, or is static, is TID008. The generated members are not virtual, so an inheritable class would let a subclass quietly change equality and parsing.

**The witness.** A struct is its own witness: `default(TSelf)`. A class registers an instance of itself. Its generated `Empty` is `public static readonly T Empty = TypedIdSupport.RegisterWitness(new T(...))`, and generic code calls `TypedIdSupport.GetWitness<T>()`. If nothing is registered yet, `GetWitness` runs the class's static initialiser with `RuntimeHelpers.RunClassConstructor` and looks again, so a converter can be created before the ID type has been used. This needs no reflection beyond `typeof(T).TypeHandle`, so trimming does not break it.

`GetWitness` returns `ITypedId<T>` and caches it, so a struct is boxed once rather than per call.

**No self-referencing constraints.** `ITypedId<TSelf>`, `ITypedId<TSelf, TValue>` and `TypedIdJsonConverter<TId>` no longer say `where TSelf : struct` or `where TSelf : ITypedId<TSelf>`. `TypedIdJsonConverter` was the reason: the `System.Text.Json` source generator reads an ID before this generator has written its half, so a converter constrained to an interface the ID does not yet implement looks invalid to it.

**"No ID".** A struct's `default` is the empty ID, as before. A class has two values: `null`, meaning there is no ID object, and `Empty`, the real all-zero ID. They are different, and `Empty` is never treated as unset. Equality, `CompareTo` and the comparison operators accept `null` on either side, and `null` sorts first.

**Equality.** A plain class gets generated `Equals(T?)`, `Equals(object?)`, `GetHashCode`, `==` and `!=`. A sealed record class keeps the compiler's, which compare the one field. Both give value equality.

**Parsing.** `TryParse(string?, out T? result)` sets `result` to `null` on failure. `IParsable<T>` is implemented explicitly, and for a class the `out` parameter carries `[MaybeNullWhen(false)]` to match the interface.

**JSON.** The generic converter is unchanged. `System.Text.Json` handles `null` before it reaches the converter. The `System.Text.Json` source generator cannot see the attribute this generator writes, so for a class it builds the ID with a parameterless constructor that does not exist, and the build fails. An ID used in a source-generated context carries `[JsonConverter]` itself, and the generator does not add a second one. For a struct this is optional.

**EF Core.** The converters and the key generator accept classes. A class key is `null` until EF Core generates it, and a null key cannot be tracked, so with key generation off it has to be assigned.

## Consequences
- Easier: IDs fit code bases that use classes or records.
- Harder: a class ID has a null to think about, which a struct does not. `Empty` and `null` are not the same, and the documentation says so.
- Harder: an ID in a `System.Text.Json` source-generated context needs the attribute written by hand. A struct can also use the context's `Converters` list. A class cannot.
- A class allocates for every ID. Prefer a struct where that matters.
