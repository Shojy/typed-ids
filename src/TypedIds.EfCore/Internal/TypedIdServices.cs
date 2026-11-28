using System;
using System.Linq;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TypedIds.EfCore.Internal;

/// <summary>Registers the typed ID services in EF Core's own service provider.</summary>
internal static class TypedIdServices
{
    public static void Register(IServiceCollection services, TypedIdEfCoreOptions options)
    {
        // UseTypedIds and AddEntityFrameworkTypedIds may both run. The first one wins.
        if (services.Any(descriptor => descriptor.ServiceType == typeof(Marker)))
        {
            return;
        }

        services.AddSingleton<Marker>();
        services.AddSingleton(options.Clone());

        // Decorate rather than replace, so a provider's own converter selector keeps working.
        var previous = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(IValueConverterSelector));
        services.Replace(ServiceDescriptor.Singleton<IValueConverterSelector>(provider => new TypedIdValueConverterSelector(
            previous is null
                ? ActivatorUtilities.CreateInstance<ValueConverterSelector>(provider)
                : Resolve(provider, previous),
            provider.GetRequiredService<TypedIdEfCoreOptions>())));

        services.TryAddEnumerable(ServiceDescriptor.Scoped<IConventionSetPlugin, TypedIdConventionSetPlugin>());
    }

    private static IValueConverterSelector Resolve(IServiceProvider provider, ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance is IValueConverterSelector instance)
        {
            return instance;
        }

        if (descriptor.ImplementationFactory is { } factory)
        {
            return (IValueConverterSelector)factory(provider);
        }

        return (IValueConverterSelector)ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!);
    }

    private sealed class Marker
    {
    }
}
