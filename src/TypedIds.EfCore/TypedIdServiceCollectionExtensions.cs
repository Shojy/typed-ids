using System;
using Microsoft.Extensions.DependencyInjection;
using TypedIds.EfCore.Internal;

namespace TypedIds.EfCore;

/// <summary>Registers typed ID support in a service collection that EF Core uses as its internal service provider.</summary>
public static class TypedIdServiceCollectionExtensions
{
    /// <summary>
    /// Adds typed ID support to EF Core's internal services. This is only for applications that supply their own
    /// internal service provider with <c>UseInternalServiceProvider</c>. Everyone else calls
    /// <see cref="TypedIdDbContextOptionsExtensions.UseTypedIds(Microsoft.EntityFrameworkCore.DbContextOptionsBuilder, System.Action{TypedIdEfCoreOptions}?)"/>.
    /// Call it after the provider's own <c>AddEntityFramework...()</c>.
    /// </summary>
    /// <param name="services">The service collection that will become EF Core's internal service provider.</param>
    /// <param name="configure">Optional settings. See <see cref="TypedIdEfCoreOptions"/>.</param>
    /// <returns>The same collection, so calls can be chained.</returns>
    public static IServiceCollection AddEntityFrameworkTypedIds(this IServiceCollection services, Action<TypedIdEfCoreOptions>? configure = null)
    {
#if NET6_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(services);
#endif
        var options = new TypedIdEfCoreOptions();
        configure?.Invoke(options);

        TypedIdServices.Register(services, options);
        return services;
    }
}
