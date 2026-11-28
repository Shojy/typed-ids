using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TypedIds.EfCore.Tests;

/// <summary>The same behaviour as for struct IDs, for IDs declared as classes and record classes.</summary>
public sealed class ReferenceTypeStorageTests : IDisposable
{
    private readonly SqliteFixture _sqlite = new();

    private ValueDb Open(bool createSchema = true)
        => SqliteFixture.Create<ValueDb>(b => _sqlite.Sqlite(b).UseTypedIds(), createSchema);

    private PrefixedDb OpenPrefixed(bool createSchema = true)
        => SqliteFixture.Create<PrefixedDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString), createSchema);

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public void An_entity_added_without_a_class_id_gets_one_of_the_declared_backing()
    {
        using var db = Open();
        var customer = new Customer { Name = "Ada" };
        var invoice = new Invoice { Customer = customer, Total = 12.5m };
        var coupon = new Coupon { Label = "spring" };

        db.AddRange(customer, invoice, coupon);
        db.SaveChanges();

        Assert.Matches("^cus_[0-9a-f]{32}$", customer.Id.ToString());
        Assert.Equal('7', customer.Id.ToString()[4 + 12]);
        Assert.Matches("^inv_[0-9a-hjkmnp-tv-z]{26}$", invoice.Id.ToString());
        Assert.Matches("^cpn_[A-Za-z0-9_-]{21}$", coupon.Id.ToString());
    }

    [Fact]
    public void Generated_class_ids_are_unique_and_in_creation_order()
    {
        using var db = Open();
        var customers = Enumerable.Range(0, 200).Select(i => new Customer { Name = "c" + i }).ToList();

        db.AddRange(customers);
        db.SaveChanges();

        Assert.Equal(200, customers.Select(c => c.Id).Distinct().Count());
        Assert.Equal(customers.Select(c => c.Id), customers.Select(c => c.Id).OrderBy(id => id));
    }

    [Fact]
    public void Class_ids_are_stored_as_the_raw_value_without_the_prefix()
    {
        using var db = Open();
        var customer = new Customer { Name = "Ada" };
        var invoice = new Invoice { Customer = customer };
        var coupon = new Coupon { Label = "spring" };
        db.AddRange(customer, invoice, coupon);
        db.SaveChanges();

        Assert.Equal(customer.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Customers")!));
        Assert.Equal(invoice.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Invoices")!));
        Assert.Equal(customer.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT CustomerId FROM Invoices")!));
        Assert.Equal(coupon.Id.Value, (string)_sqlite.Scalar("SELECT Id FROM Coupons")!);
    }

    [Fact]
    public void Class_ids_read_back_equal_and_foreign_keys_are_discovered()
    {
        Guid saved;
        using (var db = Open())
        {
            var customer = new Customer { Name = "Ada" };
            customer.Invoices.Add(new Invoice { Total = 1 });
            customer.Invoices.Add(new Invoice { Total = 2 });
            db.Add(customer);
            db.SaveChanges();
            saved = customer.Id.Value;

            var foreignKey = db.Model.FindEntityType(typeof(Invoice))!.GetForeignKeys().First(fk => fk.PrincipalEntityType.ClrType == typeof(Customer));
            Assert.Equal(nameof(Invoice.CustomerId), foreignKey.Properties.Single().Name);
            Assert.All(customer.Invoices, invoice => Assert.Equal(customer.Id, invoice.CustomerId));
        }

        using var fresh = Open(createSchema: false);
        var loaded = fresh.Customers.Include(c => c.Invoices).Single();

        Assert.Equal(saved, loaded.Id.Value);
        Assert.Equal(2, loaded.Invoices.Count);
        Assert.All(loaded.Invoices, invoice => Assert.Equal(loaded.Id, invoice.CustomerId));
    }

    [Fact]
    public void Optional_class_ids_round_trip_both_null_and_set()
    {
        using var db = Open();
        var referrer = new Customer { Name = "Referrer" };
        var referred = new Customer { Name = "Referred", ReferredBy = referrer };
        var coupon = new Coupon { Label = "spring" };
        db.AddRange(referrer, referred, coupon);
        db.AddRange(
            new Invoice { Customer = referrer },
            new Invoice { Customer = referred, Coupon = coupon });
        db.SaveChanges();

        using var fresh = Open(createSchema: false);
        var customers = fresh.Customers.ToDictionary(c => c.Name);
        var invoices = fresh.Invoices.OrderBy(i => i.Id).ToList();

        Assert.Null(customers["Referrer"].ReferredById);
        Assert.Equal(referrer.Id, customers["Referred"].ReferredById);
        Assert.Null(invoices[0].CouponId);
        Assert.Equal(coupon.Id, invoices[1].CouponId);
    }

    [Fact]
    public void Queries_by_class_id_translate_to_sql()
    {
        using var db = Open();
        var ada = new Customer { Name = "Ada" };
        var bob = new Customer { Name = "Bob", ReferredBy = ada };
        ada.Invoices.Add(new Invoice { Total = 5 });
        db.AddRange(ada, bob);
        db.SaveChanges();
        var adaId = ada.Id;
        var ids = new List<CustomerId> { ada.Id, bob.Id };

        Assert.Equal("Ada", db.Customers.Single(c => c.Id == adaId).Name);
        Assert.Equal(2, db.Customers.Count(c => ids.Contains(c.Id)));
        Assert.Equal(1, db.Invoices.Count(i => i.CustomerId == adaId));
        Assert.Equal(1, db.Customers.Count(c => c.ReferredById == adaId));
        Assert.Equal(1, db.Customers.Count(c => c.ReferredById == null));
        Assert.Equal(new[] { ada.Id, bob.Id }, db.Customers.OrderBy(c => c.Id).Select(c => c.Id).ToArray());
        Assert.Equal(1, db.Customers.Where(c => c.Id == adaId).ExecuteUpdate(s => s.SetProperty(c => c.Name, "Ada L.")));
        Assert.Equal("Ada L.", db.Customers.AsNoTracking().Single(c => c.Id == adaId).Name);
        Assert.Equal(1, db.Invoices.GroupBy(i => i.CustomerId).Count());
    }

    [Fact]
    public void Find_returns_the_tracked_instance_for_a_class_id()
    {
        using var db = Open();
        var customer = new Customer { Name = "Ada" };
        db.Add(customer);
        db.SaveChanges();

        Assert.Same(customer, db.Customers.Find(customer.Id));
    }

    [Fact]
    public void An_explicit_class_id_is_kept_and_so_is_the_empty_id()
    {
        using var db = Open();
        var chosen = CustomerId.New();
        db.Add(new Customer { Id = chosen, Name = "Chosen" });
        db.SaveChanges();

        Assert.Equal(chosen, db.Customers.Single().Id);

        // Empty is a real value, not "unset". Only null makes EF Core generate an ID.
        db.Add(new Customer { Id = CustomerId.Empty, Name = "Empty" });
        db.SaveChanges();

        Assert.Equal(Guid.Empty, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Customers WHERE Name = 'Empty'")!));
    }

    [Fact]
    public void The_model_records_the_converter_for_class_ids()
    {
        using var db = Open();

        var customer = db.Model.FindEntityType(typeof(Customer))!.FindProperty(nameof(Customer.Id))!;
        var coupon = db.Model.FindEntityType(typeof(Coupon))!.FindProperty(nameof(Coupon.Id))!;

        Assert.IsType<TypedIdValueConverter<CustomerId, Guid>>(customer.GetTypeMapping().Converter);
        Assert.IsType<TypedIdValueConverter<CouponId, string>>(coupon.GetTypeMapping().Converter);
        Assert.Equal(21, coupon.FindRelationalTypeMapping()!.Size);
    }

    [Fact]
    public void Prefixed_storage_writes_the_full_text_for_class_ids()
    {
        using var db = OpenPrefixed();
        var customer = new Customer { Name = "Ada" };
        var invoice = new Invoice { Customer = customer };
        var coupon = new Coupon { Label = "spring" };
        db.AddRange(customer, invoice, coupon);
        db.SaveChanges();

        Assert.Equal(customer.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Customers"));
        Assert.Equal(invoice.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Invoices"));
        Assert.Equal(customer.Id.ToString(), _sqlite.Scalar("SELECT CustomerId FROM Invoices"));
        Assert.Equal(coupon.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Coupons"));
        Assert.Equal(36, db.Model.FindEntityType(typeof(Customer))!.FindProperty(nameof(Customer.Id))!.FindRelationalTypeMapping()!.Size);
        Assert.Equal(25, db.Model.FindEntityType(typeof(Coupon))!.FindProperty(nameof(Coupon.Id))!.FindRelationalTypeMapping()!.Size);
        Assert.IsType<TypedIdStringConverter<CustomerId>>(
            db.Model.FindEntityType(typeof(Customer))!.FindProperty(nameof(Customer.Id))!.GetTypeMapping().Converter);
    }

    [Fact]
    public void Prefixed_class_ids_round_trip_and_query()
    {
        CustomerId id;
        using (var db = OpenPrefixed())
        {
            var customer = new Customer { Name = "Ada" };
            db.Add(customer);
            db.SaveChanges();
            id = customer.Id;
        }

        using var fresh = OpenPrefixed(createSchema: false);

        Assert.Equal(id, fresh.Customers.Single(c => c.Id == id).Id);
    }

    [Fact]
    public void HasTypedIdStorage_works_on_class_ids_and_on_optional_class_ids()
    {
        using var db = SqliteFixture.Create<OverrideDb>(b => _sqlite.Sqlite(b).UseTypedIds());
        var referrer = new Customer { Name = "Referrer" };
        var customer = new Customer { Name = "Ada", ReferredBy = referrer };
        var coupon = new Coupon { Label = "spring" };
        var invoice = new Invoice { Customer = customer, Coupon = coupon };
        db.AddRange(referrer, customer, coupon, invoice);
        db.SaveChanges();

        Assert.Equal(customer.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Customers WHERE Name = 'Ada'"));
        Assert.Equal(referrer.Id.ToString(), _sqlite.Scalar("SELECT ReferredById FROM Customers WHERE Name = 'Ada'"));
        Assert.Equal(coupon.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Coupons"));
        // Untouched properties keep the default raw value.
        Assert.Equal(invoice.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Invoices")!));

        using var fresh = SqliteFixture.Reopen<OverrideDb>(b => _sqlite.Sqlite(b).UseTypedIds());
        var loaded = fresh.Customers.Include(c => c.ReferredBy).Single(c => c.Name == "Ada");
        Assert.Equal(customer.Id, loaded.Id);
        Assert.Equal(referrer.Id, loaded.ReferredBy!.Id);
    }

    [Fact]
    public void With_key_generation_off_a_class_key_must_be_assigned_because_EF_Core_cannot_track_a_null_key()
    {
        using var db = SqliteFixture.Create<NoGenerationDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.GenerateKeys = false));

        var error = Assert.Throws<InvalidOperationException>(() => db.Add(new Customer { Name = "Ada" }));
        Assert.Contains("null", error.Message, StringComparison.Ordinal);

        // The failed Add leaves that context unusable, so assigning the ID is shown on a fresh one.
        using var fresh = SqliteFixture.Reopen<NoGenerationDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.GenerateKeys = false));
        var assigned = new Customer { Id = CustomerId.New(), Name = "Ada" };
        fresh.Add(assigned);
        fresh.SaveChanges();
        Assert.Equal(assigned.Id, fresh.Customers.Single().Id);
    }

    [Fact]
    public void A_struct_and_a_class_id_can_share_one_model()
    {
        using var db = Open();
        var user = new User { Name = "Ada" };
        var customer = new Customer { Name = "Ada" };
        db.AddRange(user, customer);
        db.SaveChanges();

        Assert.StartsWith("usr_", user.Id.ToString(), StringComparison.Ordinal);
        Assert.StartsWith("cus_", customer.Id.ToString(), StringComparison.Ordinal);
        Assert.Equal(user.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Users")!));
        Assert.Equal(customer.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Customers")!));
    }

    [Fact]
    public void The_selector_offers_converters_for_class_ids_and_leaves_other_types_alone()
    {
        using var db = Open();
        var selector = db.GetService<IValueConverterSelector>();

        Assert.Single(selector.Select(typeof(CustomerId), typeof(Guid)));
        Assert.Single(selector.Select(typeof(CustomerId), typeof(string)));
        Assert.Empty(selector.Select(typeof(CustomerId), typeof(int)));
        Assert.Single(selector.Select(typeof(CouponId), typeof(string)));
    }
}
