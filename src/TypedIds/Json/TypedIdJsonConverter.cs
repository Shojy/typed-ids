using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using TypedIds.Internal;

namespace TypedIds.Json;

/// <summary>
/// Reads and writes a typed ID as its string form, prefix included, for example <c>"usr_c171ad2dbe954ebba0f8ac3eabf88a51"</c>.
/// Also works for dictionary keys. The generator puts this converter on every typed ID, so no registration is needed.
/// </summary>
/// <remarks>
/// For an ID that is a class, a JSON <c>null</c> reads as <see langword="null"/> and a <see langword="null"/> ID is written
/// as JSON <c>null</c>. <c>System.Text.Json</c> handles both before the converter is called.
/// </remarks>
/// <typeparam name="TId">The typed ID: a struct, or a sealed class.</typeparam>
public sealed class TypedIdJsonConverter<TId> : JsonConverter<TId>
{
    // Only a witness for the generated parser. See ITypedId<TSelf>. TId has no constraint, see TypedIdSupport.GetWitness.
    private readonly ITypedId<TId> _witness = TypedIdSupport.GetWitness<TId>();

    /// <inheritdoc />
    public override TId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String && reader.TokenType != JsonTokenType.PropertyName)
        {
            throw new JsonException($"Expected a JSON string for {typeof(TId).Name}, but found {reader.TokenType}.");
        }

        var text = reader.GetString();

        if (_witness.TryParseId(text, out var id))
        {
            return id!;
        }

        throw new JsonException($"The value '{text}' is not a valid {typeof(TId).Name}.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
        => writer.WriteStringValue(value?.ToString() ?? string.Empty);

    /// <inheritdoc />
    public override TId ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => Read(ref reader, typeToConvert, options);

    /// <inheritdoc />
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
        => writer.WritePropertyName(value?.ToString() ?? string.Empty);
}
