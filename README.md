# TypedIds

Strongly typed IDs for .NET, written as a Roslyn source generator. Put an attribute on a partial type and the generator writes the rest: creating, parsing, formatting, equality, ordering, JSON, and (with a second package) EF Core.

```csharp
using TypedIds;

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;

var id = UserId.New();              // usr_01a2243636b571e4a536c7dbd827d394
UserId.Parse(id.ToString()) == id;  // true
```

A `UserId` cannot be passed where an `OrderId` is expected, and the prefix says what an ID is when you meet it in a log, a URL or a database.

- **Four backing types.** UUIDv7 (the default), UUIDv4, ULID and Nano ID.
- **An optional prefix per type.** `usr_`, `ord_`, or none.
- **Four declaration forms.** `record struct`, `struct`, sealed `record` and sealed `class`.
- **System.Text.Json** converters, including dictionary keys, and binding in ASP.NET Core minimal APIs and MVC.
- **TypeConverter** on every ID, so ASP.NET Core Identity keys, MVC and Razor Pages binding and configuration binding work.
- **EF Core** support for keys, foreign keys and composite keys, with client-side key generation.
- **Guid interop.** `FromGuid` and `AsGuid()` for UUID and ULID IDs.
- **Targets** `net11.0`, `net10.0`, `netstandard2.1` and `netstandard2.0`, so IDs can live in any domain library.

## Install

| Package | Contains |
|---------|----------|
| `Shojy.TypedIds` | The attribute, the generator, the `System.Text.Json` converters and the `TypeConverter`. Reference this one |
| `Shojy.TypedIds.EfCore` | EF Core converters, key generation and `UseTypedIds()` |

The name `TypedIds` was already taken on nuget.org, so the packages are called `Shojy.TypedIds` and `Shojy.TypedIds.EfCore`. The assembly and the namespaces are still `TypedIds`.

Releases are made automatically when a pull request with a `feat`, `fix`, `perf` or breaking change is merged into `main`, starting at 1.0.0 ([how](docs/releasing.md)). Until the first one is published, build the packages yourself and add the output folder as a package source:

```powershell
dotnet pack TypedIds.slnx -c Release -o <folder>
```

## Declare an ID

```csharp
[TypedId("usr_")]                              public readonly partial record struct UserId;
[TypedId("ord_", BackingTypes.ULID)]           public sealed partial record OrderId;
[TypedId("cus_", BackingTypes.UUIDv4)]         public sealed partial class CustomerId;
[TypedId("ses_", BackingTypes.NanoID)]         public readonly partial struct SessionId { }
[TypedId]                                      public readonly partial record struct PlainId;
```

Both attribute arguments are optional. The prefix defaults to none and the backing type to UUIDv7. The prefix is used exactly as written, so include the separator yourself.

| Backing | Value | Written as | Example |
|---------|-------|------------|---------|
| `UUIDv7` (default) | `Guid` | 32 lowercase hex digits | `usr_01a2243636b571e4a536c7dbd827d394` |
| `UUIDv4` | `Guid` | 32 lowercase hex digits | `ord_c171ad2dbe954ebba0f8ac3eabf88a51` |
| `ULID` | `Guid` | 26 lowercase Crockford base 32 characters | `evt_01aryz6s41tsv4rrffq69g5fav` |
| `NanoID` | `string` | 21 characters from `A-Za-z0-9_-` | `ses_V1StGXR8_Z5jdHi6B-myT` |

Write `readonly partial`, not `partial readonly`. A class must be `sealed`.

## Use it

```csharp
var id = UserId.New();
UserId.TryParse("usr_01a2243636b571e4a536c7dbd827d394", out var parsed);

id == parsed;                            // value equality
id < UserId.New();                       // UUIDv7 and ULID IDs sort by creation time
Guid guid = id.AsGuid();                 // for systems that only know Guid
UserId same = UserId.FromGuid(guid);
```

**JSON.** An ID is written as its string, with the prefix, and an ID with the wrong prefix is rejected when it is read.

```csharp
JsonSerializer.Serialize(new { Id = id });   // {"Id":"usr_01a2243636b571e4a536c7dbd827d394"}
```

**ASP.NET Core.** IDs bind from routes, query strings and JSON bodies. An invalid ID is a 400.

```csharp
app.MapGet("/users/{id}", (UserId id) => ...);
```

**EF Core.** One call, after the provider. Keys are generated when you add an entity without one.

```csharp
services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(connectionString)
    .UseTypedIds());
```

By default the column holds the raw value (a `Guid`, or the Nano ID string) and the prefix stays out of the database. `UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString)` stores the full `usr_…` text instead. It can also be set per property.

Only SQLite has been tested with EF Core so far.

## Documentation

Start at [docs/README.md](docs/README.md).

| | |
|---|---|
| [Usage guide](docs/usage.md) | Declaring IDs, JSON, ASP.NET Core, EF Core, diagnostics, limits |
| [Architecture](docs/architecture.md) | The projects and how generated code reaches generic code |
| [ID formats](docs/spec/id-formats.md) | The exact text, parsing, ordering and empty-value rules |
| [Decisions](docs/decisions/) | Why things are the way they are |

## Building

The .NET 11 SDK is needed, because the libraries target `net11.0`. `global.json` pins it.

```powershell
dotnet build TypedIds.slnx
dotnet test TypedIds.slnx
```

`TypedIds.Tests` also runs on `net8.0` and, on Windows, `net48`. Those targets pick the .NET Standard builds of the library, so both of them run for real.

The scripts behind the release workflow have their own tests: `Invoke-Pester tests/scripts` (Pester 5 or later).

## Licence

[MIT](LICENSE).
