using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TypedIds.EfCore.Internal;

/// <summary>
/// Teaches EF Core how to store every typed ID, with no per-type or per-assembly configuration.
/// </summary>
/// <remarks>
/// <para>
/// EF only discovers a property of a custom struct type, a foreign key for example, if it already knows how to
/// map that type. Offering the converter here is what makes that work. It wraps the selector that was registered
/// before it, so a provider's own converters are still used.
/// </para>
/// </remarks>
internal sealed class TypedIdValueConverterSelector : IValueConverterSelector
{
    private readonly IValueConverterSelector _inner;
    private readonly TypedIdEfCoreOptions _options;
    private readonly ConcurrentDictionary<(Type Model, Type? Provider), ValueConverterInfo[]> _cache = new();

    public TypedIdValueConverterSelector(IValueConverterSelector inner, TypedIdEfCoreOptions options)
    {
        _inner = inner;
        _options = options;
    }

    public IEnumerable<ValueConverterInfo> Select(Type modelClrType, Type? providerClrType = null)
    {
        var idType = Nullable.GetUnderlyingType(modelClrType) ?? modelClrType;
        var metadata = TypedIdMetadata.Find(idType);

        return metadata is null
            ? _inner.Select(modelClrType, providerClrType)
            : _cache.GetOrAdd((idType, providerClrType), key => Offer(metadata, key.Provider));
    }

    private ValueConverterInfo[] Offer(TypedIdMetadata metadata, Type? providerClrType)
    {
        // The configured storage comes first, so it is what EF picks when nothing narrows the choice.
        var order = _options.Storage == TypedIdStorage.PrefixedString
            ? new[] { TypedIdStorage.PrefixedString, TypedIdStorage.Value }
            : new[] { TypedIdStorage.Value, TypedIdStorage.PrefixedString };

        // A Nano ID is a string either way, so the two would be indistinguishable to EF. Offer the configured one.
        // The other is still available through HasTypedIdStorage.
        if (metadata.ValueType == typeof(string))
        {
            order = order.Take(1).ToArray();
        }

        return order
            .Select(storage => Describe(metadata, storage))
            .Where(info => providerClrType is null || info.ProviderClrType == providerClrType)
            .ToArray();
    }

    private static ValueConverterInfo Describe(TypedIdMetadata metadata, TypedIdStorage storage)
        => new ValueConverterInfo(
            metadata.IdType,
            TypedIdConverters.ProviderType(metadata, storage),
            _ => TypedIdConverters.Create(metadata, storage),
            TypedIdConverters.Hints(metadata, storage));
}
