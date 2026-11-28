using System;

namespace TypedIds;

/// <summary>Implemented by every generated typed ID. Useful for validation and for scanning assemblies.</summary>
public interface ITypedId
{
    /// <summary>
    /// <see langword="true"/> for <c>default</c>: the all-zero ID, which stands for "no ID".
    /// </summary>
    bool IsEmpty { get; }
}

/// <summary>
/// The operations generic infrastructure needs from a typed ID, such as the JSON converter and the EF Core value generator.
/// </summary>
/// <remarks>
/// <para>
/// The two members below are <em>witness</em> members. They are instance members that ignore instance state, and
/// generic code calls them on <c>default(TSelf)</c>. This does the job of static abstract members while still
/// working when the ID is declared in a <c>netstandard2.0</c> project, which has no static abstract members.
/// See <c>docs/decisions/0003-witness-pattern.md</c>.
/// </para>
/// <para>The generator implements them explicitly, so they do not appear on the ID type itself.</para>
/// </remarks>
/// <typeparam name="TSelf">The ID type itself.</typeparam>
public interface ITypedId<TSelf> : ITypedId, IEquatable<TSelf>
    where TSelf : struct, ITypedId<TSelf>
{
    /// <summary>Creates a new ID of the backing type the ID declares. Call on <c>default(TSelf)</c>.</summary>
    TSelf NewId();

    /// <summary>
    /// Parses the string form, prefix included. Call on <c>default(TSelf)</c>.
    /// Returns <see langword="false"/> rather than throwing when the text is not a valid ID.
    /// </summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="id">The parsed ID, or <c>default</c> when parsing fails.</param>
    bool TryParseId(string? text, out TSelf id);
}

/// <summary>A typed ID that exposes the raw value it wraps.</summary>
/// <typeparam name="TSelf">The ID type itself.</typeparam>
/// <typeparam name="TValue">The raw value: <see cref="Guid"/> for UUID and ULID backing, <see cref="string"/> for Nano ID.</typeparam>
public interface ITypedId<TSelf, TValue> : ITypedId<TSelf>
    where TSelf : struct, ITypedId<TSelf, TValue>
    where TValue : notnull
{
    /// <summary>The raw value, without any prefix.</summary>
    TValue Value { get; }
}
