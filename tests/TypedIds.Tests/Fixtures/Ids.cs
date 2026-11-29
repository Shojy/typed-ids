using TypedIds;

namespace TypedIds.Tests.Fixtures;

// One of everything the generator supports. If any of these stop compiling, the generated code is wrong.

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;

[TypedId("ord_", BackingTypes.UUIDv4)]
public readonly partial record struct OrderId;

[TypedId("evt_", BackingTypes.ULID)]
public readonly partial record struct EventId;

[TypedId("ses_", BackingTypes.NanoID)]
public readonly partial record struct SessionId;

/// <summary>Both attribute arguments omitted: no prefix, UUIDv7.</summary>
[TypedId]
public readonly partial record struct PlainId;

/// <summary>A plain struct rather than a record struct, with only the prefix given.</summary>
[TypedId("acc_")]
public readonly partial struct AccountId;

/// <summary>Not <c>readonly</c>, with only the backing type given.</summary>
[TypedId(BackingTypes.ULID)]
public partial struct JobId;

[TypedId("key_", BackingTypes.NanoID)]
public readonly partial struct ApiKeyId;

[TypedId(backingType: BackingTypes.UUIDv4)]
public readonly partial record struct NamedArgumentId;

[TypedId("int_")]
internal readonly partial record struct InternalId;

/// <summary>Opts out of the type converter.</summary>
[TypedId("nco_", DisableTypeConverter = true)]
public readonly partial record struct NoConverterId;

/// <summary>The default, written out.</summary>
[TypedId("yco_", BackingTypes.ULID, DisableTypeConverter = false)]
public readonly partial record struct ExplicitConverterId;

public partial class Outer
{
    public partial struct Inner
    {
        [TypedId("nst_", BackingTypes.ULID)]
        public readonly partial record struct NestedId;
    }
}
