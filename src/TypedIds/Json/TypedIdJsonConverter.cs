using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TypedIds.Json;

/// <summary>
/// Reads and writes a typed ID as its string form, prefix included, for example <c>"usr_c171ad2dbe954ebba0f8ac3eabf88a51"</c>.
/// Also works for dictionary keys. The generator puts this converter on every typed ID, so no registration is needed.
/// </summary>
/// <typeparam name="TId">The typed ID.</typeparam>
public sealed class TypedIdJsonConverter<TId> : JsonConverter<TId>
    where TId : struct, ITypedId<TId>
{
    /// <inheritdoc />
    public override TId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String && reader.TokenType != JsonTokenType.PropertyName)
        {
            throw new JsonException($"Expected a JSON string for {typeof(TId).Name}, but found {reader.TokenType}.");
        }

        var text = reader.GetString();

        // default(TId) is only a witness for the generated parser. See ITypedId<TSelf>.
        if (default(TId).TryParseId(text, out var id))
        {
            return id;
        }

        throw new JsonException($"The value '{text}' is not a valid {typeof(TId).Name}.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString() ?? string.Empty);

    /// <inheritdoc />
    public override TId ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => Read(ref reader, typeToConvert, options);

    /// <inheritdoc />
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
        => writer.WritePropertyName(value.ToString() ?? string.Empty);
}
