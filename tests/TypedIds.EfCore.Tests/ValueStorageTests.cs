using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TypedIds.EfCore.Tests;

public sealed class ValueStorageTests : IDisposable
{
    private readonly SqliteFixture _sqlite = new();

    private ValueDb Open(bool createSchema = true)
        => SqliteFixture.Create<ValueDb>(b => _sqlite.Sqlite(b).UseTypedIds(), createSchema);

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public void An_entity_added_without_an_id_gets_one_of_the_declared_backing()
    {
        using var db = Open();
        var user = new User { Name = "Ada" };
        var order = new Order { Total = 12.5m, User = user };
        var evt = new AuditEvent { Message = "created" };
        var tag = new Tag { Label = "vip" };

        db.AddRange(user, order, evt, tag);
        db.SaveChanges();

        Assert.Matches("^usr_[0-9a-f]{32}$", user.Id.ToString());
        Assert.Equal('7', user.Id.ToString()[4 + 12]);
        Assert.Matches("^ord_[0-9a-f]{32}$", order.Id.ToString());
        Assert.Equal('4', order.Id.ToString()[4 + 12]);
        Assert.Matches("^evt_[0-9a-hjkmnp-tv-z]{26}$", evt.Id.ToString());
        Assert.Matches("^tag_[A-Za-z0-9_-]{21}$", tag.Id.ToString());
    }

    [Fact]
    public void Generated_ids_are_unique_and_in_creation_order()
    {
        using var db = Open();
        var users = Enumerable.Range(0, 200).Select(i => new User { Name = "u" + i }).ToList();

        db.AddRange(users);
        db.SaveChanges();

        Assert.Equal(200, users.Select(u => u.Id).Distinct().Count());
        Assert.Equal(users.Select(u => u.Id), users.Select(u => u.Id).OrderBy(id => id));
    }

    [Fact]
    public void Guid_backed_ids_are_stored_as_the_bare_guid_without_the_prefix()
    {
        using var db = Open();
        var user = new User { Name = "Ada" };
        db.Add(user);
        db.SaveChanges();

        var raw = (string)_sqlite.Scalar("SELECT Id FROM Users")!;

        Assert.Equal(user.Id.Value, Guid.Parse(raw));
        Assert.DoesNotContain("usr_", raw, StringComparison.Ordinal);
    }

    [Fact]
    public void A_ulid_is_stored_as_the_guid_it_is_held_in()
    {
        using var db = Open();
        var evt = new AuditEvent { Message = "created" };
        db.Add(evt);
        db.SaveChanges();

        Assert.Equal(evt.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Events")!));
    }

    [Fact]
    public void A_nano_id_is_stored_as_the_bare_string_without_the_prefix()
    {
        using var db = Open();
        var tag = new Tag { Label = "vip" };
        db.Add(tag);
        db.SaveChanges();

        Assert.Equal(tag.Id.Value, (string)_sqlite.Scalar("SELECT Id FROM Tags")!);
    }

    [Fact]
    public void Ids_read_back_equal_to_the_ones_saved()
    {
        Guid savedUser;
        using (var db = Open())
        {
            var user = new User { Name = "Ada" };
            db.Add(user);
            db.Add(new Order { User = user });
            db.SaveChanges();
            savedUser = user.Id.Value;
        }

        using var fresh = Open(createSchema: false);
        var loaded = fresh.Users.Include(u => u.Orders).Single();

        Assert.Equal(savedUser, loaded.Id.Value);
        Assert.Equal(loaded.Id, Assert.Single(loaded.Orders).UserId);
    }

    [Fact]
    public void Foreign_key_properties_are_discovered_and_filled_in()
    {
        using var db = Open();
        var user = new User { Name = "Ada" };
        user.Orders.Add(new Order { Total = 1 });
        user.Orders.Add(new Order { Total = 2 });
        db.Add(user);
        db.SaveChanges();

        var foreignKey = db.Model.FindEntityType(typeof(Order))!.GetForeignKeys().Single();

        Assert.Equal(nameof(Order.UserId), foreignKey.Properties.Single().Name);
        Assert.All(user.Orders, order => Assert.Equal(user.Id, order.UserId));
    }

    [Fact]
    public void Nullable_ids_round_trip_both_null_and_set()
    {
        using var db = Open();
        var boss = new User { Name = "Boss" };
        var report = new User { Name = "Report", Manager = boss };
        db.AddRange(boss, report);
        db.SaveChanges();

        using var fresh = Open(createSchema: false);
        var users = fresh.Users.ToDictionary(u => u.Name);

        Assert.Null(users["Boss"].ManagerId);
        Assert.Equal(boss.Id, users["Report"].ManagerId);
    }

    [Fact]
    public void Composite_keys_of_typed_ids_work_and_are_not_generated()
    {
        using var db = Open();
        var user = new User { Name = "Ada" };
        var tag = new Tag { Label = "vip" };
        db.AddRange(user, tag);
        db.SaveChanges();

        db.Add(new UserTag { UserId = user.Id, TagId = tag.Id });
        db.SaveChanges();

        var link = db.UserTags.Single();
        Assert.Equal(user.Id, link.UserId);
        Assert.Equal(tag.Id, link.TagId);
    }

    [Fact]
    public void Queries_by_id_translate_to_sql()
    {
        using var db = Open();
        var ada = new User { Name = "Ada" };
        var bob = new User { Name = "Bob" };
        ada.Orders.Add(new Order { Total = 5 });
        db.AddRange(ada, bob);
        db.SaveChanges();
        var adaId = ada.Id;
        var ids = new List<UserId> { ada.Id, bob.Id };

        Assert.Equal("Ada", db.Users.Single(u => u.Id == adaId).Name);
        Assert.Equal(2, db.Users.Count(u => ids.Contains(u.Id)));
        Assert.Equal(1, db.Orders.Count(o => o.UserId == adaId));
        Assert.Equal(new[] { ada.Id, bob.Id }, db.Users.OrderBy(u => u.Id).Select(u => u.Id).ToArray());
        Assert.Equal(1, db.Users.Where(u => u.Id == adaId).ExecuteUpdate(s => s.SetProperty(u => u.Name, "Ada L.")));
        Assert.Equal("Ada L.", db.Users.AsNoTracking().Single(u => u.Id == adaId).Name);
        Assert.Equal(2, db.Users.Select(u => new { u.Id, u.Name }).ToList().Count);
        Assert.Equal(1, db.Orders.GroupBy(o => o.UserId).Count());
    }

    [Fact]
    public void An_explicit_id_is_kept_not_replaced()
    {
        using var db = Open();
        var chosen = UserId.New();
        db.Add(new User { Id = chosen, Name = "Ada" });
        db.SaveChanges();

        Assert.Equal(chosen, db.Users.Single().Id);
    }

    [Fact]
    public void The_model_records_the_converter_and_the_column_size_for_nano_ids()
    {
        using var db = Open();

        var user = db.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Id))!;
        var tag = db.Model.FindEntityType(typeof(Tag))!.FindProperty(nameof(Tag.Id))!;

        // The converter comes from the type mapping, not from per-property configuration.
        Assert.IsType<TypedIdValueConverter<UserId, Guid>>(user.GetTypeMapping().Converter);
        Assert.IsType<TypedIdValueConverter<TagId, string>>(tag.GetTypeMapping().Converter);
        Assert.Equal(typeof(Guid), user.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Equal(21, tag.FindRelationalTypeMapping()!.Size);
    }

    [Fact]
    public void Ordinary_properties_next_to_typed_ids_are_unaffected()
    {
        using var db = Open();
        db.Add(new Order { Total = 19.99m, User = new User { Name = "Ada" } });
        db.SaveChanges();

        Assert.Equal(19.99m, db.Orders.Single().Total);
        Assert.Equal("Ada", db.Users.Single().Name);
    }

    [Fact]
    public void Tracking_the_same_entity_twice_by_id_resolves_to_one_instance()
    {
        using var db = Open();
        var user = new User { Name = "Ada" };
        db.Add(user);
        db.SaveChanges();

        var found = db.Users.Find(user.Id);

        Assert.Same(user, found);
    }
}
