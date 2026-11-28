using System;

namespace TypedIds;

/// <summary>
/// Marks a <c>partial struct</c>, <c>partial record struct</c>, <c>sealed partial class</c> or
/// <c>sealed partial record</c> as a typed ID. The source generator adds the value, generation, parsing,
/// formatting, equality, ordering and <c>System.Text.Json</c> support.
/// </summary>
/// <example>
/// <code>
/// [TypedId("usr_", BackingTypes.UUIDv7)]
/// public readonly partial record struct UserId;
///
/// [TypedId("ord_")]
/// public sealed partial record OrderId;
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
}
