using System;
using System.Collections.Concurrent;
using System.Reflection;

namespace TypedIds;

/// <summary>
/// What a generated typed ID declares about itself, read once from its <see cref="TypedIdAttribute"/> and cached.
/// Used by infrastructure such as the EF Core integration. Application code rarely needs it.
/// </summary>
public sealed class TypedIdMetadata
{
    private static readonly ConcurrentDictionary<Type, TypedIdMetadata?> Cache = new();

    private TypedIdMetadata(Type idType, string prefix, BackingTypes backingType, Type valueType)
    {
        IdType = idType;
        Prefix = prefix;
        BackingType = backingType;
        ValueType = valueType;
        ValueTextLength = backingType switch
        {
            BackingTypes.UUIDv7 or BackingTypes.UUIDv4 => 32,
            BackingTypes.ULID => 26,
            _ => Internal.TypedIdSupport.NanoIdLength,
        };
    }

    /// <summary>The typed ID struct.</summary>
    public Type IdType { get; }

    /// <summary>The prefix written in front of the ID. Empty when there is none.</summary>
    public string Prefix { get; }

    /// <summary>How new IDs are generated.</summary>
    public BackingTypes BackingType { get; }

    /// <summary>The raw value type: <see cref="Guid"/> for UUID and ULID backing, <see cref="string"/> for Nano ID.</summary>
    public Type ValueType { get; }

    /// <summary>The number of characters the ID takes as text, not counting the prefix.</summary>
    public int ValueTextLength { get; }

    /// <summary>The number of characters the ID takes as text, prefix included.</summary>
    public int TextLength => Prefix.Length + ValueTextLength;

    /// <summary>
    /// Returns the metadata for a typed ID type, or <see langword="null"/> when the type is not a generated typed ID.
    /// A <see cref="Nullable{T}"/> of a typed ID is treated as the typed ID.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    public static TypedIdMetadata? Find(Type type)
    {
#if NET6_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(type);
#else
        if (type is null)
        {
            throw new ArgumentNullException(nameof(type));
        }
#endif

        return Cache.GetOrAdd(Nullable.GetUnderlyingType(type) ?? type, Create);
    }

    /// <summary>Returns the metadata for a typed ID type, and throws when the type is not a generated typed ID.</summary>
    /// <param name="type">The type to inspect.</param>
    public static TypedIdMetadata Get(Type type)
        => Find(type) ?? throw new ArgumentException($"'{type}' is not a typed ID. Put [TypedId] on a partial struct.", nameof(type));

    private static TypedIdMetadata? Create(Type type)
    {
        if (!type.IsValueType)
        {
            return null;
        }

        var attribute = type.GetCustomAttribute<TypedIdAttribute>(inherit: false);
        if (attribute is null)
        {
            return null;
        }

        foreach (var contract in type.GetInterfaces())
        {
            if (contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(ITypedId<,>))
            {
                return new TypedIdMetadata(type, attribute.Prefix, attribute.BackingType, contract.GetGenericArguments()[1]);
            }
        }

        return null;
    }
}
