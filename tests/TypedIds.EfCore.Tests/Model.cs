using Microsoft.EntityFrameworkCore;
using TypedIds;

namespace TypedIds.EfCore.Tests;

[TypedId("usr_")]
public readonly partial record struct UserId;

[TypedId("ord_", BackingTypes.UUIDv4)]
public readonly partial record struct OrderId;

[TypedId("evt_", BackingTypes.ULID)]
public readonly partial record struct EventId;

[TypedId("tag_", BackingTypes.NanoID)]
public readonly partial record struct TagId;

// The same three backings as classes. A class ID is null until EF Core generates it, so keys say "= null!".

[TypedId("cus_")]
public sealed partial class CustomerId;

[TypedId("inv_", BackingTypes.ULID)]
public sealed partial record InvoiceId;

[TypedId("cpn_", BackingTypes.NanoID)]
public sealed partial class CouponId;

public class User
{
    public UserId Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public UserId? ManagerId { get; set; }

    public User? Manager { get; set; }

    public List<Order> Orders { get; set; } = new();
}

public class Order
{
    public OrderId Id { get; set; }

    public UserId UserId { get; set; }

    public User? User { get; set; }

    public decimal Total { get; set; }
}

public class AuditEvent
{
    public EventId Id { get; set; }

    public string Message { get; set; } = string.Empty;
}

public class Tag
{
    public TagId Id { get; set; }

    public string Label { get; set; } = string.Empty;
}

/// <summary>Composite key made of two typed IDs. Neither part is generated.</summary>
public class UserTag
{
    public UserId UserId { get; set; }

    public TagId TagId { get; set; }
}

public class Customer
{
    public CustomerId Id { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public CustomerId? ReferredById { get; set; }

    public Customer? ReferredBy { get; set; }

    public List<Invoice> Invoices { get; set; } = new();
}

public class Invoice
{
    public InvoiceId Id { get; set; } = null!;

    public CustomerId CustomerId { get; set; } = null!;

    public Customer? Customer { get; set; }

    public CouponId? CouponId { get; set; }

    public Coupon? Coupon { get; set; }

    public decimal Total { get; set; }
}

public class Coupon
{
    public CouponId Id { get; set; } = null!;

    public string Label { get; set; } = string.Empty;
}

/// <summary>The shape every test database shares. Each subclass is its own context type, because EF caches one model per type.</summary>
public abstract class TestDbBase : DbContext
{
    protected TestDbBase(DbContextOptions options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<AuditEvent> Events => Set<AuditEvent>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<UserTag> UserTags => Set<UserTag>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasOne(u => u.Manager).WithMany().HasForeignKey(u => u.ManagerId);
        modelBuilder.Entity<UserTag>().HasKey(t => new { t.UserId, t.TagId });
        modelBuilder.Entity<Customer>().HasOne(c => c.ReferredBy).WithMany().HasForeignKey(c => c.ReferredById);
        modelBuilder.Entity<Invoice>().HasOne(i => i.Coupon).WithMany().HasForeignKey(i => i.CouponId);
    }
}

/// <summary>Defaults: raw values in the columns, keys generated.</summary>
public sealed class ValueDb : TestDbBase
{
    public ValueDb(DbContextOptions<ValueDb> options)
        : base(options)
    {
    }
}

/// <summary>Every typed ID column holds the prefixed string.</summary>
public sealed class PrefixedDb : TestDbBase
{
    public PrefixedDb(DbContextOptions<PrefixedDb> options)
        : base(options)
    {
    }
}

/// <summary>Raw values by default, with a few properties changed one at a time.</summary>
public sealed class OverrideDb : TestDbBase
{
    public OverrideDb(DbContextOptions<OverrideDb> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().Property(u => u.Id).HasTypedIdStorage(TypedIdStorage.PrefixedString);
        modelBuilder.Entity<User>().Property(u => u.ManagerId).HasTypedIdStorage(TypedIdStorage.PrefixedString);
        modelBuilder.Entity<Tag>().Property(t => t.Id).HasTypedIdStorage(TypedIdStorage.PrefixedString);
        modelBuilder.Entity<AuditEvent>().Property(e => e.Id).HasConversion<string>();

        // Classes use the same call. An optional class ID is just the class, so there is one overload for both.
        modelBuilder.Entity<Customer>().Property(c => c.Id).HasTypedIdStorage(TypedIdStorage.PrefixedString);
        modelBuilder.Entity<Customer>().Property(c => c.ReferredById).HasTypedIdStorage(TypedIdStorage.PrefixedString);
        modelBuilder.Entity<Coupon>().Property(c => c.Id).HasTypedIdStorage(TypedIdStorage.PrefixedString);
    }
}

/// <summary>Key generation switched off in the options.</summary>
public sealed class NoGenerationDb : TestDbBase
{
    public NoGenerationDb(DbContextOptions<NoGenerationDb> options)
        : base(options)
    {
    }
}

/// <summary>Key generation switched off for one entity, in the model.</summary>
public sealed class ManualKeyDb : TestDbBase
{
    public ManualKeyDb(DbContextOptions<ManualKeyDb> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>().Property(u => u.Id).ValueGeneratedNever();
    }
}

/// <summary>Registered through <c>UseTypedIds()</c> before the provider.</summary>
public sealed class ProviderLastDb : TestDbBase
{
    public ProviderLastDb(DbContextOptions<ProviderLastDb> options)
        : base(options)
    {
    }
}

/// <summary>Registered through <c>AddEntityFrameworkTypedIds()</c> on an application-supplied internal service provider.</summary>
public sealed class InternalProviderDb : TestDbBase
{
    public InternalProviderDb(DbContextOptions<InternalProviderDb> options)
        : base(options)
    {
    }
}

/// <summary>Never calls <c>UseTypedIds()</c>.</summary>
public sealed class UnregisteredDb : TestDbBase
{
    public UnregisteredDb(DbContextOptions<UnregisteredDb> options)
        : base(options)
    {
    }
}
