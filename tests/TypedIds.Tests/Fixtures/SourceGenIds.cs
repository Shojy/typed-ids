using System.Text.Json.Serialization;
using TypedIds.Json;

namespace TypedIds.Tests.Fixtures;

// For System.Text.Json source generation, the ID carries [JsonConverter] itself. The System.Text.Json generator
// cannot see the attribute the TypedIds generator would write, so without this it would try to build the class with
// a parameterless constructor. When the attribute is already here, the TypedIds generator leaves it alone.

[TypedId("sgc_")]
[JsonConverter(typeof(TypedIdJsonConverter<SourceGenCustomerId>))]
public sealed partial class SourceGenCustomerId;

[TypedId("sgt_", BackingTypes.NanoID)]
[JsonConverter(typeof(TypedIdJsonConverter<SourceGenTokenId>))]
public sealed partial record SourceGenTokenId;
