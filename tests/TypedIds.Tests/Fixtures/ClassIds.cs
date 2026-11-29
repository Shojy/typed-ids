using TypedIds;

namespace TypedIds.Tests.Fixtures;

// Reference-type IDs. A class has to be sealed. Both a plain class and a record class are covered, for every backing.

[TypedId("cus_")]
public sealed partial class CustomerId;

[TypedId("inv_", BackingTypes.ULID)]
public sealed partial record InvoiceId;

[TypedId("shp_", BackingTypes.UUIDv4)]
public sealed partial record ShipmentId;

[TypedId("cpn_", BackingTypes.NanoID)]
public sealed partial class CouponId;

[TypedId("tkn_", BackingTypes.NanoID)]
public sealed partial record TokenId;

[TypedId(BackingTypes.ULID)]
public sealed partial class UnprefixedClassId;

[TypedId]
internal sealed partial record InternalClassId;

/// <summary>Opts out of the type converter.</summary>
[TypedId("ncc_", BackingTypes.NanoID, DisableTypeConverter = true)]
public sealed partial class NoConverterClassId;

/// <summary>Only ever used by one test, so nothing else has run its static initialiser first.</summary>
[TypedId("nvr_")]
public sealed partial class NeverTouchedId;

public partial class Outer
{
    public partial class Holder
    {
        [TypedId("ncl_", BackingTypes.UUIDv4)]
        public sealed partial record NestedClassId;
    }
}
