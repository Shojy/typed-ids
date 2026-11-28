using System;
using System.Linq.Expressions;
using System.Reflection;
using TypedIds.EfCore.Internal;
using TypedIds.Internal;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace TypedIds.EfCore;

/// <summary>
/// Stores a typed ID as its raw value: a <see cref="Guid"/> for UUID and ULID backing, a string for Nano ID.
/// The prefix lives in the type, not the column.
/// </summary>
/// <typeparam name="TId">The typed ID.</typeparam>
/// <typeparam name="TValue">The raw value type.</typeparam>
public sealed class TypedIdValueConverter<TId, TValue> : ValueConverter<TId, TValue>
    where TId : ITypedId<TId, TValue>
    where TValue : notnull
{
    /// <summary>Creates the converter.</summary>
    public TypedIdValueConverter()
        : base(ToProvider(), FromProvider(), Hints())
    {
    }

    // Built by hand rather than as lambdas, so the expressions bind to the ID's own public members. A lambda over
    // the interface would box a struct on every conversion.
    private static Expression<Func<TId, TValue>> ToProvider()
    {
        var id = Expression.Parameter(typeof(TId), "id");
        var value = typeof(TId).GetProperty(nameof(ITypedId<TId, TValue>.Value), BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"{typeof(TId)} has no public Value property.");
        return Expression.Lambda<Func<TId, TValue>>(Expression.Property(id, value), id);
    }

    private static Expression<Func<TValue, TId>> FromProvider()
    {
        var value = Expression.Parameter(typeof(TValue), "value");
        var constructor = typeof(TId).GetConstructor(new[] { typeof(TValue) })
            ?? throw new InvalidOperationException($"{typeof(TId)} has no public constructor taking a {typeof(TValue)}.");
        return Expression.Lambda<Func<TValue, TId>>(Expression.New(constructor, value), value);
    }

    private static ConverterMappingHints? Hints()
        => typeof(TValue) == typeof(string)
            ? new ConverterMappingHints(size: TypedIdMetadata.Get(typeof(TId)).ValueTextLength, unicode: false)
            : null;
}

/// <summary>
/// Stores a typed ID as its full text, prefix included, such as <c>usr_c171ad2dbe954ebba0f8ac3eabf88a51</c>.
/// Reading a value with the wrong prefix or a malformed value throws <see cref="FormatException"/>.
/// </summary>
/// <typeparam name="TId">The typed ID.</typeparam>
public sealed class TypedIdStringConverter<TId> : ValueConverter<TId, string>
    where TId : ITypedId<TId>
{
    /// <summary>Creates the converter.</summary>
    public TypedIdStringConverter()
        : base(ToProvider(), FromProvider(), Hints())
    {
    }

    private static Expression<Func<TId, string>> ToProvider()
    {
        var id = Expression.Parameter(typeof(TId), "id");
        var toString = typeof(TId).GetMethod(nameof(ToString), Type.EmptyTypes)!;
        return Expression.Lambda<Func<TId, string>>(Expression.Call(id, toString), id);
    }

    private static Expression<Func<string, TId>> FromProvider() => text => TypedIdParsing.Parse<TId>(text);

    private static ConverterMappingHints Hints()
        => new ConverterMappingHints(size: TypedIdMetadata.Get(typeof(TId)).TextLength, unicode: false);
}

/// <summary>Creates a new ID of the backing type the ID declares, for keys the caller did not set.</summary>
/// <typeparam name="TId">The typed ID.</typeparam>
public sealed class TypedIdValueGenerator<TId> : ValueGenerator<TId>
    where TId : ITypedId<TId>
{
    // Only a witness for the generated factory. See ITypedId<TSelf>.
    private readonly ITypedId<TId> _witness = TypedIdSupport.GetWitness<TId>();

    /// <summary>The IDs are real, not placeholders that the database replaces.</summary>
    public override bool GeneratesTemporaryValues => false;

    /// <inheritdoc />
    public override TId Next(EntityEntry entry) => _witness.NewId();
}
