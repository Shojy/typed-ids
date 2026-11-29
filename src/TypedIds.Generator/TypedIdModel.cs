namespace TypedIds.Generator;

/// <summary>Mirrors <c>TypedIds.BackingTypes</c>. The generator cannot reference the runtime library.</summary>
internal enum Backing
{
    UuidV7 = 0,
    UuidV4 = 1,
    Ulid = 2,
    NanoId = 3,
}

/// <summary>The four declarations a typed ID can be written as.</summary>
internal enum TypedIdKind
{
    Struct,
    RecordStruct,
    Class,
    RecordClass,
}

/// <summary>A type the typed ID is nested inside, so the generated part can be wrapped in matching declarations.</summary>
internal sealed record ContainerInfo(string Keyword, string Name);

/// <summary>
/// Everything the emitter needs, as plain data. No symbols or syntax nodes, so equal models let the
/// incremental pipeline skip regeneration.
/// </summary>
internal sealed record TypedIdModel(
    string? Namespace,
    EquatableArray<ContainerInfo> Containers,
    string Name,
    string FullyQualifiedName,
    TypedIdKind Kind,
    bool IsReadOnly,
    string Prefix,
    Backing Backing,
    bool EmitParsable,
    bool EmitJsonConverter,
    bool EmitTypeConverter,
    bool EmitNotNullWhen);

/// <summary>Either a model to emit, or the reasons there is none. Both can be present (a warning plus output).</summary>
internal sealed record ParseResult(TypedIdModel? Model, EquatableArray<DiagnosticInfo> Diagnostics);
