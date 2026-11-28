using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TypedIds.EfCore.Tests;

/// <summary>An in-memory SQLite database that lives as long as this object, shared by every context made from it.</summary>
public sealed class SqliteFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SqliteFixture()
    {
        _connection.Open();
    }

    public SqliteConnection Connection => _connection;

    public static TDb Create<TDb>(Func<DbContextOptionsBuilder<TDb>, DbContextOptionsBuilder<TDb>> configure, bool createSchema = true)
        where TDb : DbContext
    {
        var builder = new DbContextOptionsBuilder<TDb>();
        var db = (TDb)Activator.CreateInstance(typeof(TDb), configure(builder).Options)!;
        if (createSchema)
        {
            db.Database.EnsureCreated();
        }

        return db;
    }

    /// <summary>A context of the same type over the same database, without creating the schema again.</summary>
    public static TDb Reopen<TDb>(Func<DbContextOptionsBuilder<TDb>, DbContextOptionsBuilder<TDb>> configure)
        where TDb : DbContext
        => Create(configure, createSchema: false);

    public DbContextOptionsBuilder<TDb> Sqlite<TDb>(DbContextOptionsBuilder<TDb> builder)
        where TDb : DbContext
        => builder.UseSqlite(_connection);

    /// <summary>Reads one column of one row exactly as stored, bypassing EF Core.</summary>
    public object? Scalar(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    public int Execute(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteNonQuery();
    }

    public void Dispose() => _connection.Dispose();
}
