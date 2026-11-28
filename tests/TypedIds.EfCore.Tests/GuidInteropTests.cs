using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace TypedIds.EfCore.Tests;

/// <summary>
/// The point of FromGuid and AsGuid is sharing a database with a system that only knows Guids. These tests are that
/// system: it writes and reads the raw Guid column directly.
/// </summary>
public sealed class GuidInteropTests : IDisposable
{
    private readonly SqliteFixture _sqlite = new();

    private ValueDb Open() => SqliteFixture.Create<ValueDb>(b => _sqlite.Sqlite(b).UseTypedIds());

    public void Dispose() => _sqlite.Dispose();

    /// <summary>
    /// Inserts a row the way another system sharing this database would. EF Core stores a Guid in SQLite as upper case text,
    /// and SQLite compares text case-sensitively, so a row has to use that form to be found by a query.
    /// A database with a real Guid column, such as SQL Server or PostgreSQL, has no such rule.
    /// </summary>
    private void ExternalRow(string table, Guid id, string name)
        => _sqlite.Execute(string.Format(CultureInfo.InvariantCulture, "INSERT INTO {0} (Id, Name) VALUES ('{1}', '{2}')", table, id.ToString("D", CultureInfo.InvariantCulture).ToUpperInvariant(), name));

    [Fact]
    public void An_id_made_from_a_guid_is_stored_as_exactly_that_guid()
    {
        var guid = Guid.NewGuid();
        using var db = Open();

        db.Add(new User { Id = UserId.FromGuid(guid), Name = "Ada" });
        db.SaveChanges();

        Assert.Equal(guid, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Users")!));
    }

    [Fact]
    public void A_row_another_system_wrote_loads_and_gives_back_the_same_guid()
    {
        var guid = Guid.NewGuid();
        using var db = Open();
        ExternalRow("Users", guid, "External");

        var user = db.Users.Single();

        Assert.Equal(guid, user.Id.AsGuid());
        Assert.Equal(UserId.FromGuid(guid), user.Id);
    }

    [Fact]
    public void A_query_can_start_from_a_guid()
    {
        var guid = Guid.NewGuid();
        using var db = Open();
        ExternalRow("Users", guid, "External");
        var id = UserId.FromGuid(guid);

        Assert.Equal("External", db.Users.Single(u => u.Id == id).Name);
    }

    [Fact]
    public void The_same_holds_for_a_class_id()
    {
        var guid = Guid.NewGuid();
        using var db = Open();

        db.Add(new Customer { Id = CustomerId.FromGuid(guid), Name = "Written here" });
        db.SaveChanges();
        ExternalRow("Customers", Guid.Empty, "Written elsewhere");

        Assert.Equal(guid, Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Customers WHERE Name = 'Written here'")!));
        Assert.Equal(guid, db.Customers.Single(c => c.Name == "Written here").Id.AsGuid());
        Assert.Equal(CustomerId.Empty, db.Customers.Single(c => c.Name == "Written elsewhere").Id);
    }

    [Fact]
    public void A_ulid_id_stores_the_guid_that_AsGuid_returns()
    {
        using var db = Open();
        var evt = new AuditEvent { Message = "created" };

        db.Add(evt);
        db.SaveChanges();

        Assert.Equal(evt.Id.AsGuid(), Guid.Parse((string)_sqlite.Scalar("SELECT Id FROM Events")!));
        Assert.Equal(evt.Id, EventId.FromGuid(evt.Id.AsGuid()));
    }
}
