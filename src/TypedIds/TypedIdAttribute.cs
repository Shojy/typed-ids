using System;

namespace TypedIds;

/// <summary>
/// Marks a <c>partial struct</c>, <c>partial record struct</c>, <c>sealed partial class</c> or
/// <c>sealed partial record</c> as a typed ID. The source generator adds the value, generation, parsing,
/// formatting, equality, ordering, <c>System.Text.Json</c> support and a <see cref="System.ComponentModel.TypeConverter"/>.
/// </summary>
/// <example>
/// <code>
/// [TypedId("usr_", BackingTypes.UUIDv7)]
/// public readonly partial record struct UserId;
///
/// [TypedId("ord_")]
/// public sealed partial record OrderId;
///
/// [TypedId("tmp_", DisableTypeConverter = true)]
/// public readonly partial record struct TempId;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class TypedIdAttribute : Attribute
{
    /// <summary>Creates the attribute with an optional prefix and backing type.</summary>
    /// <param name="prefix">
    /// Text placed in front of the ID whenever it is written as a string, for example <c>"usr_"</c>.
    /// Used exactly as given, so include any separator. Defaults to no prefix.
    /// </param>
    /// <param name="backingType">How new IDs are generated. Defaults to <see cref="BackingTypes.UUIDv7"/>.</param>
    public TypedIdAttribute(string prefix = "", BackingTypes backingType = BackingTypes.UUIDv7)
    {
        Prefix = prefix ?? string.Empty;
        BackingType = backingType;
    }

    /// <summary>Creates the attribute with no prefix and the given backing type.</summary>
    /// <param name="backingType">How new IDs are generated.</param>
    public TypedIdAttribute(BackingTypes backingType)
        : this(string.Empty, backingType)
    {
    }

    /// <summary>The text placed in front of the ID when it is written as a string. Empty when there is none.</summary>
    public string Prefix { get; }

    /// <summary>How new IDs are generated and how they read as text.</summary>
    public BackingTypes BackingType { get; }

    /// <summary>
    /// Set to <see langword="true"/> to stop the generator putting <c>[TypeConverter]</c> on the ID. The default is
    /// <see langword="false"/>: every ID gets a <see cref="ComponentModel.TypedIdTypeConverter{TId}"/>, which lets code that
    /// reads a value from text through <see cref="System.ComponentModel.TypeDescriptor"/> (ASP.NET Core Identity, MVC
    /// and Razor Pages binding, the configuration binder) read the ID. A <c>[TypeConverter]</c> you write on the ID
    /// yourself is always left alone, so you only need this to have no type converter at all.
    /// </summary>
    public bool DisableTypeConverter { get; set; }
}
