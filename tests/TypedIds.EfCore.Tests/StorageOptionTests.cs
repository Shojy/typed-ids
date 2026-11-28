using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;

namespace TypedIds.EfCore.Tests;

public sealed class StorageOptionTests : IDisposable
{
    private readonly SqliteFixture _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public void Prefixed_storage_writes_the_full_text_for_every_backing()
    {
        using var db = SqliteFixture.Create<PrefixedDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString));
        var user = new User { Name = "Ada" };
        var evt = new AuditEvent { Message = "created" };
        var tag = new Tag { Label = "vip" };
        db.AddRange(user, new Order { User = user }, evt, tag);
        db.SaveChanges();

        Assert.Equal(user.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Users"));
        Assert.Equal(evt.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Events"));
        Assert.Equal(tag.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Tags"));
        Assert.Equal(user.Id.ToString(), _sqlite.Scalar("SELECT UserId FROM Orders"));
    }

    [Fact]
    public void Prefixed_storage_round_trips_and_queries_by_id()
    {
        using var db = SqliteFixture.Create<PrefixedDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString));
        var user = new User { Name = "Ada" };
        db.Add(user);
        db.SaveChanges();
        var id = user.Id;

        using var fresh = SqliteFixture.Reopen<PrefixedDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString));

        Assert.Equal(id, fresh.Users.Single(u => u.Id == id).Id);
    }

    [Fact]
    public void Prefixed_storage_sizes_the_column_for_the_prefix_and_value()
    {
        using var db = SqliteFixture.Create<PrefixedDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString));

        Assert.Equal(36, db.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Id))!.FindRelationalTypeMapping()!.Size);
        Assert.Equal(25, db.Model.FindEntityType(typeof(Tag))!.FindProperty(nameof(Tag.Id))!.FindRelationalTypeMapping()!.Size);
        Assert.IsType<TypedIdStringConverter<UserId>>(
            db.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Id))!.GetTypeMapping().Converter);
    }

    [Fact]
    public void A_stored_value_with_the_wrong_prefix_is_an_error_not_a_silent_misread()
    {
        using var db = SqliteFixture.Create<PrefixedDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.Storage = TypedIdStorage.PrefixedString));
        _sqlite.Execute("INSERT INTO Users (Id, Name) VALUES ('ord_c171ad2dbe954ebba0f8ac3eabf88a51', 'Mixed up')");

        var error = Record.Exception(() => db.Users.ToList());

        Assert.NotNull(error);
    }

    [Fact]
    public void Properties_can_choose_their_own_storage_one_at_a_time()
    {
        using var db = SqliteFixture.Create<OverrideDb>(b => _sqlite.Sqlite(b).UseTypedIds());
        var boss = new User { Name = "Boss" };
        var user = new User { Name = "Ada", Manager = boss };
        var order = new Order { User = user };
        var evt = new AuditEvent { Message = "created" };
        var tag = new Tag { Label = "vip" };
        db.AddRange(boss, user, order, evt, tag);
        db.SaveChanges();

        Assert.Equal(user.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Users WHERE Name = 'Ada'"));      // HasTypedIdStorage
        Assert.Equal(boss.Id.ToString(), _sqlite.Scalar("SELECT ManagerId FROM Users WHERE Name = 'Ada'")); // nullable overload
        Assert.Equal(evt.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Events"));                           // HasConversion<string>()
        Assert.Equal(tag.Id.ToString(), _sqlite.Scalar("SELECT Id FROM Tags"));                             // a Nano ID, prefixed
        // Untouched properties keep the default.
        Assert.Equal(order.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Orders")!));
    }

    [Fact]
    public void Per_property_choices_still_load_back_correctly()
    {
        Guid ada;
        using (var db = SqliteFixture.Create<OverrideDb>(b => _sqlite.Sqlite(b).UseTypedIds()))
        {
            var user = new User { Name = "Ada", Manager = new User { Name = "Boss" } };
            db.Add(user);
            db.SaveChanges();
            ada = user.Id.Value;
        }

        using var fresh = SqliteFixture.Reopen<OverrideDb>(b => _sqlite.Sqlite(b).UseTypedIds());
        var loaded = fresh.Users.Include(u => u.Manager).Single(u => u.Name == "Ada");

        Assert.Equal(ada, loaded.Id.Value);
        Assert.Equal("Boss", loaded.Manager!.Name);
        Assert.Equal(loaded.Manager.Id, loaded.ManagerId);
    }

    [Fact]
    public void Turning_off_key_generation_leaves_new_keys_empty()
    {
        using var db = SqliteFixture.Create<NoGenerationDb>(b => _sqlite.Sqlite(b).UseTypedIds(o => o.GenerateKeys = false));
        var user = new User { Name = "Ada" };

        db.Add(user);

        Assert.True(user.Id.IsEmpty);
    }

    [Fact]
    public void Explicit_configuration_beats_the_generation_convention()
    {
        using var db = SqliteFixture.Create<ManualKeyDb>(b => _sqlite.Sqlite(b).UseTypedIds());
        var user = new User { Name = "Ada" };

        db.Add(user);

        Assert.True(user.Id.IsEmpty);
    }

    [Fact]
    public void Registration_works_when_it_comes_before_the_provider()
    {
        using var db = SqliteFixture.Create<ProviderLastDb>(b => b.UseTypedIds().UseSqlite(_sqlite.Connection));
        var user = new User { Name = "Ada" };
        user.Orders.Add(new Order());

        db.Add(user);
        db.SaveChanges();

        Assert.Equal(user.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Users")!));
        Assert.Equal(user.Id, db.Orders.Single().UserId);
    }

    [Fact]
    public void Registration_works_through_an_application_supplied_internal_service_provider()
    {
        var internalServices = new ServiceCollection()
            .AddEntityFrameworkSqlite()
            .AddEntityFrameworkTypedIds()
            .BuildServiceProvider();

        using var db = SqliteFixture.Create<InternalProviderDb>(b => _sqlite.Sqlite(b).UseInternalServiceProvider(internalServices));
        var user = new User { Name = "Ada" };
        db.Add(user);
        db.SaveChanges();

        Assert.Equal(user.Id.Value, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Users")!));
    }

    [Fact]
    public void Calling_both_registrations_is_harmless()
    {
        var internalServices = new ServiceCollection()
            .AddEntityFrameworkSqlite()
            .AddEntityFrameworkTypedIds()
            .BuildServiceProvider();

        using var db = SqliteFixture.Create<InternalProviderDb>(b => _sqlite.Sqlite(b).UseInternalServiceProvider(internalServices).UseTypedIds());
        db.Add(new User { Name = "Ada" });
        db.SaveChanges();

        Assert.Equal(1, db.Users.Count());
    }

    [Fact]
    public void Without_registration_EF_Core_cannot_map_the_ids()
    {
        // EF does not recognise the struct as a mappable type, so it finds no key and no property to map.
        Assert.Throws<InvalidOperationException>(() => SqliteFixture.Create<UnregisteredDb>(b => _sqlite.Sqlite(b)));
    }

    [Fact]
    public void The_selector_leaves_other_types_to_the_provider()
    {
        using var db = SqliteFixture.Create<ValueDb>(b => _sqlite.Sqlite(b).UseTypedIds());
        var selector = db.GetService<IValueConverterSelector>();

        Assert.NotEmpty(selector.Select(typeof(DayOfWeek), typeof(string)));   // EF's built-in enum to string
        Assert.Empty(selector.Select(typeof(UserId), typeof(int)));            // a typed ID has no integer form
        Assert.Single(selector.Select(typeof(UserId?), typeof(Guid)));
    }
}
