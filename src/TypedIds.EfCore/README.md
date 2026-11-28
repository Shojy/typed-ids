# TypedIds.EfCore

EF Core support for [TypedIds](../TypedIds/README.md).

```csharp
services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(connectionString)
    .UseTypedIds());
```

See the repository `docs` folder for the full guide.
