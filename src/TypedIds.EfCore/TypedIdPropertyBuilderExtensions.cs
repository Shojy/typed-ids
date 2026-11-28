using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TypedIds.EfCore.Internal;

namespace TypedIds.EfCore;

/// <summary>Fluent API for choosing how one typed ID property is stored.</summary>
public static class TypedIdPropertyBuilderExtensions
{
    /// <summary>
    /// Stores this property as the raw value or as the prefixed string, whatever
    /// <see cref="TypedIdEfCoreOptions.Storage"/> says for the rest of the model.
    /// Works for IDs declared as structs and as classes. An optional class ID is just the class, so this overload covers it.
    /// The constraint is the non-generic <see cref="ITypedId"/>, marked nullable, so both <c>CustomerId</c> and <c>CustomerId?</c> are accepted.
    /// </summary>
    /// <typeparam name="TId">The typed ID.</typeparam>
    /// <param name="builder">The property being configured.</param>
    /// <param name="storage">What the column holds.</param>
    /// <returns>The same builder, so calls can be chained.</returns>
    public static PropertyBuilder<TId> HasTypedIdStorage<TId>(this PropertyBuilder<TId> builder, TypedIdStorage storage)
        where TId : ITypedId?
    {
        builder.HasConversion(TypedIdConverters.Create(TypedIdMetadata.Get(typeof(TId)), storage));
        return builder;
    }

    /// <summary>Stores this optional struct ID as the raw value or as the prefixed string.</summary>
    /// <typeparam name="TId">The typed ID struct.</typeparam>
    /// <param name="builder">The property being configured.</param>
    /// <param name="storage">What the column holds.</param>
    /// <returns>The same builder, so calls can be chained.</returns>
    public static PropertyBuilder<TId?> HasTypedIdStorage<TId>(this PropertyBuilder<TId?> builder, TypedIdStorage storage)
        where TId : struct, ITypedId<TId>
    {
        builder.HasConversion(TypedIdConverters.Create(TypedIdMetadata.Get(typeof(TId)), storage));
        return builder;
    }
}
