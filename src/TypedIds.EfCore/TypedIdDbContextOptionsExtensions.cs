using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TypedIds.EfCore.Internal;

namespace TypedIds.EfCore;

/// <summary>Registers typed ID support with EF Core.</summary>
public static class TypedIdDbContextOptionsExtensions
{
    /// <summary>
    /// Lets EF Core store typed IDs, as keys, foreign keys and ordinary properties, and generates keys for entities
    /// added without one. Call it after the database provider, for example <c>UseSqlite(...).UseTypedIds()</c>.
    /// </summary>
    /// <param name="optionsBuilder">The builder to add typed ID support to.</param>
    /// <param name="configure">Optional settings. See <see cref="TypedIdEfCoreOptions"/>.</param>
    /// <returns>The same builder, so calls can be chained.</returns>
    public static DbContextOptionsBuilder UseTypedIds(this DbContextOptionsBuilder optionsBuilder, Action<TypedIdEfCoreOptions>? configure = null)
    {
#if NET6_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(optionsBuilder);
#endif
        var options = new TypedIdEfCoreOptions();
        configure?.Invoke(options);

        ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(new TypedIdOptionsExtension(options));
        return optionsBuilder;
    }

    /// <inheritdoc cref="UseTypedIds(DbContextOptionsBuilder, Action{TypedIdEfCoreOptions}?)"/>
    /// <typeparam name="TContext">The context the builder is for.</typeparam>
    public static DbContextOptionsBuilder<TContext> UseTypedIds<TContext>(this DbContextOptionsBuilder<TContext> optionsBuilder, Action<TypedIdEfCoreOptions>? configure = null)
        where TContext : DbContext
    {
        UseTypedIds((DbContextOptionsBuilder)optionsBuilder, configure);
        return optionsBuilder;
    }
}
