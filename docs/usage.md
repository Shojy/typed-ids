# Using TypedIds

## Install

```powershell
dotnet add package TypedIds
dotnet add package TypedIds.EfCore   # only if you use EF Core
```

`TypedIds` carries the source generator inside it. Nothing else needs referencing.

## Declare an ID

```csharp
using TypedIds;

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;
```

- The type must be `partial`. It may be a `record struct` or a plain `struct`, `readonly` or not.
- Write `readonly partial`, not `partial readonly`. C# requires `partial` to come immediately before `struct` or `record`, and the other order fails with CS0267.
- A plain `struct` written with a semicolon (`partial struct Foo;`) needs C# 12. On older language versions write `partial struct Foo { }`.
- Both attribute arguments are optional.

```csharp
[TypedId]                                   // no prefix, UUIDv7
[TypedId("usr_")]                           // prefix, UUIDv7
[TypedId(BackingTypes.ULID)]                // no prefix, ULID
[TypedId("usr_", BackingTypes.NanoID)]      // both
[TypedId(backingType: BackingTypes.UUIDv4)] // named
```

The prefix is used exactly as written. Include the separator yourself. Use up to 64 letters, digits, `_`, `-`, `.` or `:`.

### Backing types

| Value | Raw value | Written as | Example |
|-------|-----------|------------|---------|
| `UUIDv7` (default) | `Guid` | 32 lowercase hex digits | `usr_01a2243636b571e4a536c7dbd827d394` |
| `UUIDv4` | `Guid` | 32 lowercase hex digits | `ord_c171ad2dbe954ebba0f8ac3eabf88a51` |
| `ULID` | `Guid` | 26 lowercase Crockford base 32 characters | `evt_01aryz6s41tsv4rrffq69g5fav` |
| `NanoID` | `string` | 21 characters from `A-Za-z0-9_-` | `ses_V1StGXR8_Z5jdHi6B-myT` |

Full rules are in [spec/id-formats.md](spec/id-formats.md).

## What you get

| Member | Purpose |
|--------|---------|
| `New()` | Creates a new ID of the declared backing type |
| `Parse(string)`, `TryParse(string?, out T)` | Read the string form. `Parse` throws `FormatException` |
| `ToString()` | The prefix followed by the value |
| `Value` | The raw `Guid` or `string`, without the prefix |
| `Prefix` | The prefix, as a `const string` |
| `IsEmpty`, `Empty` | `default` is "no ID": all zeros |
| `==`, `!=`, `Equals`, `GetHashCode` | Value equality |
| `<`, `>`, `<=`, `>=`, `CompareTo` | Ordering. UUIDv7 and ULID order by creation time |
| `new T(Guid)` or `new T(string)` | Wrap an existing value |
| `IParsable<T>` | When the target is .NET 7 or later and the language version is C# 11 or later |

## JSON

Every ID is written as its string form, including as a dictionary key. Reading an ID with the wrong prefix throws `JsonException`, so an `ord_…` value can never land in a `UserId`.

```csharp
JsonSerializer.Serialize(new { Id = UserId.New() });  // {"Id":"usr_01a2243636b571e4a536c7dbd827d394"}
```

The generator puts `[JsonConverter(typeof(TypedIdJsonConverter<T>))]` on the ID, so there is nothing to register.

### System.Text.Json source generation

The `System.Text.Json` source generator cannot see code that another generator writes, so it does not know about the converter attribute. Without help it writes each ID as `{}`. List the converters on the context:

```csharp
[JsonSourceGenerationOptions(Converters = new[]
{
    typeof(TypedIdJsonConverter<UserId>),
    typeof(TypedIdJsonConverter<OrderId>),
})]
[JsonSerializable(typeof(Order))]
internal partial class AppJsonContext : JsonSerializerContext;
```

## ASP.NET Core

Minimal APIs bind IDs from the route, the query string and JSON bodies, and MVC controllers bind them from the route and JSON bodies, with no extra setup. An invalid ID gives a 400 response.

```csharp
app.MapGet("/users/{id}", (UserId id) => ...);
```

## EF Core

```csharp
services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(connectionString)
    .UseTypedIds());
```

Call `UseTypedIds()` after the provider. That is all the configuration there is. IDs work as keys, foreign keys, nullable properties and parts of composite keys, and queries by ID translate to SQL.

### What the column holds

| `TypedIdStorage` | Column | Notes |
|------------------|--------|-------|
| `Value` (default) | The raw value: `uuid`, `uniqueidentifier` or text for a `Guid`, text for a Nano ID | Compact. The prefix is not in the database |
| `PrefixedString` | The full text, `usr_…` | Wider. Self-describing |

```csharp
// For the whole model
.UseTypedIds(options => options.Storage = TypedIdStorage.PrefixedString)

// For one property
modelBuilder.Entity<User>().Property(u => u.Id).HasTypedIdStorage(TypedIdStorage.PrefixedString);

// Asking EF for a string gives the prefixed form too
modelBuilder.Entity<User>().Property(u => u.Id).HasConversion<string>();
```

### Keys

A single-column primary key of an ID type is generated on the client when the entity is added without one, using the backing type the ID declares. A `UserId` backed by a ULID gets a ULID.

```csharp
db.Add(new User { Name = "Ada" });   // Id is filled in
```

Explicit configuration wins: `ValueGeneratedNever()` turns generation off for one key, and `options.GenerateKeys = false` turns it off everywhere. Composite keys and keys that are also foreign keys are never generated.

### Your own service provider

If you pass your own internal service provider with `UseInternalServiceProvider`, register the services on it instead:

```csharp
new ServiceCollection().AddEntityFrameworkSqlite().AddEntityFrameworkTypedIds();
```

## Diagnostics

| ID | Meaning |
|----|---------|
| TID001 | The type is not `partial` |
| TID002 | A containing type is not `partial` |
| TID003 | The type, or a type containing it, is generic |
| TID004 | A `record struct` declares a parameter list. Remove it |
| TID005 | The prefix has characters that are not allowed, or is over 64 characters |
| TID006 | The backing type is not a `BackingTypes` value |
| TID007 | The project's language version is older than C# 8 |

## Limits

- Tested with SQLite only. The converters map to `Guid` and `string`, which every EF Core provider handles, but SQL Server, PostgreSQL and MySQL are untested.
- On SQL Server, `uniqueidentifier` columns sort in their own byte order, so UUIDv7 and ULID values may not insert sequentially there. If clustered-index locality matters, measure it.
- UUIDv7 and ULID values are strictly increasing within one process. Across processes they are ordered to the millisecond.
- Newtonsoft.Json is not supported.
- OpenAPI schema generation and Native AOT have not been tested.
