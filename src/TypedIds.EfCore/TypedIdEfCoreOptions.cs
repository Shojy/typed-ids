namespace TypedIds.EfCore;

/// <summary>Options for <see cref="TypedIdDbContextOptionsExtensions.UseTypedIds(Microsoft.EntityFrameworkCore.DbContextOptionsBuilder, System.Action{TypedIdEfCoreOptions}?)"/>.</summary>
public sealed class TypedIdEfCoreOptions
{
    /// <summary>
    /// What typed ID columns hold unless a property says otherwise. Defaults to <see cref="TypedIdStorage.Value"/>.
    /// A property can override this with <see cref="TypedIdPropertyBuilderExtensions.HasTypedIdStorage{TId}(Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder{TId}, TypedIdStorage)"/>
    /// or by asking EF for a string with <c>HasConversion&lt;string&gt;()</c>.
    /// </summary>
    public TypedIdStorage Storage { get; set; } = TypedIdStorage.Value;

    /// <summary>
    /// When <see langword="true"/> (the default), a single-column primary key of a typed ID type is filled in with a
    /// new ID when the entity is added without one. The new ID follows the backing type the ID declares.
    /// Explicit configuration such as <c>ValueGeneratedNever()</c> still wins.
    /// </summary>
    public bool GenerateKeys { get; set; } = true;

    internal TypedIdEfCoreOptions Clone() => (TypedIdEfCoreOptions)MemberwiseClone();
}
