# TypedIds

Strongly typed IDs generated from an attribute, as a struct, record struct, sealed class or sealed record.

```csharp
using TypedIds;

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;

var id = UserId.New();      // usr_01a2b3c4d5e67f8091a2b3c4d5e6f708
UserId.Parse(id.ToString()) // round-trips
```

See the repository `docs` folder for the full guide.
