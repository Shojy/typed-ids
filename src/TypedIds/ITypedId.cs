using System;

namespace TypedIds;

/// <summary>Implemented by every generated typed ID. Useful for validation and for scanning assemblies.</summary>
public interface ITypedId
{
    /// <summary>
    /// <see langword="true"/> for the all-zero ID, which stands for "no ID". For a struct that is <c>default</c>.
    /// For a class it is the <c>Empty</c> instance, and <see langword="null"/> means there is no ID object at all.
    /// </summary>
    bool IsEmpty { get; }
}

/// <summary>
/// The operations generic infrastructure needs from a typed ID, such as the JSON converter and the EF Core value generator.
/// </summary>
/// <remarks>
/// <para>
/// The two members below are <em>witness</em> members. They are instance members that ignore instance state, so
/// generic code can call them on any instance of the ID. This does the job of static abstract members while still
/// working when the ID is declared in a <c>netstandard2.0</c> project, which has no static abstract members.
/// Generic code gets the instance from <see cref="Internal.TypedIdSupport.GetWitness{TId}"/>: <c>default</c> for a
/// struct, and the ID's <c>Empty</c> instance for a class.
/// See <c>docs/decisions/0003-witness-pattern.md</c>.
/// </para>
/// <para>The generator implements them explicitly, so they do not appear on the ID type itself.</para>
/// </remarks>
/// <typeparam name="TSelf">The ID type itself. A struct or a sealed class.</typeparam>
public interface ITypedId<TSelf> : ITypedId, IEquatable<TSelf>
{
    /// <summary>Creates a new ID of the backing type the ID declares. Call on the witness.</summary>
    TSelf NewId();

    /// <summary>
    /// Parses the string form, prefix included. Call on the witness.
    /// Returns <see langword="false"/> rather than throwing when the text is not a valid ID.
    /// </summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="id">The parsed ID. <c>default</c> when parsing fails, which is <see langword="null"/> for a class.</param>
    bool TryParseId(string? text, out TSelf? id);
}

/// <summary>A typed ID that exposes the raw value it wraps.</summary>
/// <typeparam name="TSelf">The ID type itself.</typeparam>
/// <typeparam name="TValue">The raw value: <see cref="Guid"/> for UUID and ULID backing, <see cref="string"/> for Nano ID.</typeparam>
public interface ITypedId<TSelf, TValue> : ITypedId<TSelf>
    where TValue : notnull
{
    /// <summary>The raw value, without any prefix.</summary>
    TValue Value { get; }
}
