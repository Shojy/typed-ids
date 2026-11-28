# 0003: Generic code reaches generated code through a witness, not static abstract members
Status: superseded by 0006
Date: 2026-11-28

## Context
The JSON converter and the EF Core value generator are generic over the ID type. They need to create a new ID and parse text without knowing which ID they have. The natural tool is a static abstract interface member, such as `static abstract TSelf New()`.

`netstandard2.0` and `netstandard2.1` have no static abstract members, and a project that targets them cannot implement an interface that has any. A domain library that targets `netstandard2.0` is a normal home for typed IDs, and the brief asked for the packages to support .NET Standard.

## Decision
`ITypedId<TSelf>` has two instance members, `NewId()` and `TryParseId(string?, out TSelf)`. They ignore the instance. Generic code calls them on `default(TSelf)`:

```csharp
if (default(TId).TryParseId(text, out var id)) ...
```

The generator implements them explicitly, so they do not show up on the ID type. The struct constraint on `TSelf` means `default(TSelf)` is always a usable instance, and calling an interface member through a generic constraint does not box.

Other things the generic code needs are read from the type itself: `Value` and the public constructor through reflection (to build EF Core converter expressions that do not box), and the prefix and backing type through `TypedIdMetadata`.

## Consequences
- Easier: the same generic code works for IDs declared in any project, on any target framework.
- Harder: the pattern looks odd until you know the reason, so each use has a comment pointing at this decision.
- `IParsable<T>`, which is a static abstract interface, is implemented only where the consumer's compilation has it, and explicitly, so it adds no overloads of its own. A public `Parse(string, IFormatProvider)` next to `Parse(string)` makes the CA1305 analyser flag every plain `Parse(text)` call.
