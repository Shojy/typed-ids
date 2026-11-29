using System;
using System.ComponentModel;
using System.Globalization;
using TypedIds.Internal;

namespace TypedIds.ComponentModel;

/// <summary>
/// Converts a typed ID to and from its string form, prefix included, for example <c>"usr_c171ad2dbe954ebba0f8ac3eabf88a51"</c>.
/// The generator puts this converter on every typed ID, so no registration is needed.
/// </summary>
/// <remarks>
/// <para>
/// Code that reads a value from text without knowing its type asks <see cref="TypeDescriptor"/> for a converter.
/// ASP.NET Core Identity does this to read a user's key from a claim, MVC and Razor Pages do it to bind form, query
/// and route values, and the configuration binder does it for settings.
/// </para>
/// <para>
/// Reading text that is not a valid ID, including one with another type's prefix, throws <see cref="FormatException"/>.
/// Leading and trailing white space is ignored, as it is for <see cref="Guid"/>. Writing uses <see cref="object.ToString"/>,
/// which is the string form. Nothing else is converted: an ID is never read from a <see cref="Guid"/> or a number.
/// </para>
/// </remarks>
/// <typeparam name="TId">The typed ID: a struct, or a sealed class.</typeparam>
public sealed class TypedIdTypeConverter<TId> : TypeConverter
{
    // Only a witness for the generated parser. See ITypedId<TSelf>. TId has no constraint, see TypedIdSupport.GetWitness.
    private readonly ITypedId<TId> _witness = TypedIdSupport.GetWitness<TId>();

    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        if (_witness.TryParseId(text.Trim(), out var id))
        {
            return id;
        }

        throw new FormatException($"The value '{text}' is not a valid {typeof(TId).Name}.");
    }
}
