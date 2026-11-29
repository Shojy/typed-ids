# Using TypedIds

## Install

```powershell
dotnet add package Shojy.TypedIds
dotnet add package Shojy.TypedIds.EfCore   # only if you use EF Core
```

`Shojy.TypedIds` carries the source generator inside it. Nothing else needs referencing. The package is called `Shojy.TypedIds` because `TypedIds` was already taken on nuget.org. The assembly and the namespaces are still `TypedIds`.

## Declare an ID

```csharp
using TypedIds;

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;
```

There are four ways to declare an ID:

| Declaration | Notes |
|-------------|-------|
| `readonly partial record struct UserId;` | The usual choice. No allocation, and `default` is the empty ID |
| `readonly partial struct UserId { }` | A plain struct. The generator writes the equality members |
| `sealed partial record UserId;` | A record class. The compiler writes equality |
| `sealed partial class UserId { }` | A plain class. The generator writes equality |

- The type must be `partial`. A class must also be `sealed` (TID008), because the generated members are not virtual.
- Write `readonly partial`, not `partial readonly`. C# requires `partial` to come immediately before `struct`, `class` or `record`, and the other order fails with CS0267.
- A plain `struct` or `class` written with a semicolon (`partial struct Foo;`) needs C# 12. On older language versions write `partial struct Foo { }`.
- A record class needs C# 9, and a record struct needs C# 10. Plain types need C# 8.
- Both attribute arguments are optional. `DisableTypeConverter` is an optional named property (see [Type conversion](#type-conversion)).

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
| `IsEmpty`, `Empty` | The all-zero ID, which stands for "no ID". For a struct that is `default`. For a class it is the shared `Empty` instance |
| `==`, `!=`, `Equals`, `GetHashCode` | Value equality |
| `<`, `>`, `<=`, `>=`, `CompareTo` | Ordering. UUIDv7 and ULID order by creation time |
| `new T(Guid)` or `new T(string)` | Wrap an existing value |
| `FromGuid(Guid)`, `AsGuid()` | Convert to and from a plain `Guid`. UUID and ULID IDs only, not Nano ID |
| `IParsable<T>` | When the target is .NET 7 or later and the language version is C# 11 or later |

### Guids and other systems

A UUIDv7, UUIDv4 or ULID ID is a `Guid` underneath, so it can be handed to a system that only knows `Guid`:

```csharp
Guid guid = userId.AsGuid();                 // the raw value, without the prefix
UserId fromOutside = UserId.FromGuid(guid);  // wraps any Guid, whatever its version
```

- `FromGuid` wraps whatever it is given and does not check the version. A `UserId` is generated as UUIDv7, but an ID from another system can be any version. `Guid.Empty` gives the empty ID.
- `AsGuid()` is the same as `Value`, under a name that says what it is for.
- A ULID's `Guid` holds the ULID's 16 bytes in order, so its `ToString("N")` is the hex of the ULID, and it sorts the same way as the ULID text. That is not the byte order of `Guid.ToByteArray()`. A library that converts a ULID to a `Guid` by another rule will give a different `Guid` for the same ULID, so agree the rule with the other system before relying on it.
- A Nano ID is a string and has no `Guid`, so it has neither method. Using `Value` gives the string.

### Classes and null

A class ID can be `null`, and `null` is not the empty ID. `Empty` is a real value (all zeros) that you can save and parse. `null` means there is no ID object.

- `==` and `!=` are null-safe. `id.Equals(null)` is `false`.
- `CompareTo(null)` is 1, so `null` sorts before every ID, and the comparison operators agree.
- `TryParse` sets its `out` parameter to `null` when it returns `false`.
- JSON `null` reads as `null`, and `null` is written as JSON `null`.
- With nullable reference types on, declare an ID that may be absent as `UserId?`, and one that may not as `UserId`.

## JSON

Every ID is written as its string form, including as a dictionary key. Reading an ID with the wrong prefix throws `JsonException`, so an `ord_…` value can never land in a `UserId`.

```csharp
JsonSerializer.Serialize(new { Id = UserId.New() });  // {"Id":"usr_01a2243636b571e4a536c7dbd827d394"}
```

The generator puts `[JsonConverter(typeof(TypedIdJsonConverter<T>))]` on the ID, so there is nothing to register.

### System.Text.Json source generation

The `System.Text.Json` source generator runs on your code as you wrote it, before this generator adds anything. So it never sees the `[JsonConverter]` attribute that TypedIds writes, and it plans for the ID as if it were an ordinary type. For a struct that means each ID is written as `{}`. For a class it means the generated context tries to call a constructor the ID does not have, and the build fails with CS7036.

The fix is the same for every kind of ID: write `[JsonConverter]` on the ID yourself. TypedIds notices it and does not add a second one.

```csharp
[TypedId("usr_")]
[JsonConverter(typeof(TypedIdJsonConverter<UserId>))]
public sealed partial class UserId;

[JsonSerializable(typeof(Order))]
internal partial class AppJsonContext : JsonSerializerContext;
```

For a struct ID there is a second way: list the converters on the context with `[JsonSourceGenerationOptions(Converters = ...)]`. That does not work for a class.

## Type conversion

Every ID has a `TypeConverter` that reads and writes its string form, prefix included. Code that turns text into a value without knowing the type asks `TypeDescriptor` for one, so this is what makes an ID usable there. ASP.NET Core Identity reads a user's key this way, MVC and Razor Pages use it to bind form, query and route values, and the configuration binder uses it for settings.

```csharp
var converter = TypeDescriptor.GetConverter(typeof(UserId));
var id = (UserId)converter.ConvertFromInvariantString("usr_01a2243636b571e4a536c7dbd827d394")!;
```

- Text that is not a valid ID throws `FormatException`, and an ID with another type's prefix is not valid.
- White space around the text is ignored.
- Only text is converted. An ID is never read from a `Guid` or a number, so use `FromGuid` for that.
- The generator puts `[TypeConverter(typeof(TypedIdTypeConverter<T>))]` on the ID, so there is nothing to register. If you write a `[TypeConverter]` on the ID yourself, TypedIds notices it and does not add a second one.
- To have no type converter at all, set `DisableTypeConverter` on the attribute. Nothing else about the ID changes.

```csharp
[TypedId("tmp_", DisableTypeConverter = true)]
public readonly partial record struct TempId;
```

So an ID can be the key of an Identity user. The database side is `UseTypedIds()` (see [EF Core](#ef-core)), and the ID needs no converter of its own:

```csharp
public class AppUser : IdentityUser<UserId>;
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

For a class ID, EF Core treats `null` as "not set", so initialise the property with `= null!` and let EF Core fill it in:

```csharp
public class Customer
{
    public CustomerId Id { get; set; } = null!;
    public CustomerId? ReferredById { get; set; }
}
```

`CustomerId.Empty` is a value like any other. A customer saved with `Id = CustomerId.Empty` keeps the all-zero ID. With key generation off, a class key left `null` cannot be tracked, and EF Core throws.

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
| TID004 | A record declares a parameter list. Remove it |
| TID005 | The prefix has characters that are not allowed, or is over 64 characters |
| TID006 | The backing type is not a `BackingTypes` value |
| TID007 | The project's language version is older than C# 8 |
| TID008 | A class is not `sealed`, or is `static`. Add `sealed` |

## Limits

- Tested with SQLite only. The converters map to `Guid` and `string`, which every EF Core provider handles, but SQL Server, PostgreSQL and MySQL are untested.
- On SQL Server, `uniqueidentifier` columns sort in their own byte order, so UUIDv7 and ULID values may not insert sequentially there. If clustered-index locality matters, measure it.
- UUIDv7 and ULID values are strictly increasing within one process. Across processes they are ordered to the millisecond.
- EF Core's SQLite provider stores a `Guid` as upper case text, and SQLite compares text case-sensitively. A row written by another system into a SQLite database has to use that form to be found by a query. A database with a real `Guid` column does not have this rule.
- Newtonsoft.Json is not supported.
- OpenAPI schema generation and Native AOT have not been tested.
