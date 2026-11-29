using TypedIds;

namespace TypedIds.Consumers.NetStandard;

// Compile-only. If the generated code uses anything netstandard2.0 or netstandard2.1 cannot provide, this project fails to build.

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;

[TypedId("ord_", BackingTypes.UUIDv4)]
public readonly partial record struct OrderId;

[TypedId("evt_", BackingTypes.ULID)]
public readonly partial record struct EventId;

[TypedId("ses_", BackingTypes.NanoID)]
public readonly partial record struct SessionId;

[TypedId]
public readonly partial struct PlainStruct { }

[TypedId("job_", BackingTypes.ULID)]
public partial struct MutableStruct { }

[TypedId("cus_")]
public sealed partial class CustomerId { }

[TypedId("nco_", DisableTypeConverter = true)]
public readonly partial record struct NoConverterId;

[TypedId(BackingTypes.ULID, DisableTypeConverter = true)]
public sealed partial record NoConverterClassId { }

[TypedId("inv_", BackingTypes.ULID)]
public sealed partial record InvoiceId { }

[TypedId("cpn_", BackingTypes.NanoID)]
public sealed partial class CouponId { }

[TypedId("shp_", BackingTypes.UUIDv4)]
public sealed partial record ShipmentId { }

public static class Usage
{
    private static string ClassUsage()
    {
        var customer = CustomerId.New();
        var parsed = CustomerId.Parse(customer.ToString());
        var ok = CustomerId.TryParse(customer.ToString(), out var tried);
        var ordered = customer.CompareTo(parsed) + (customer < parsed ? 1 : 0) + (customer == tried ? 1 : 0) + (customer != tried ? 1 : 0) + (CustomerId.FromGuid(customer.AsGuid()) == customer ? 1 : 0) + (InvoiceId.FromGuid(InvoiceId.New().AsGuid()) is null ? 0 : 1);
        return $"{ok}{ordered}{customer.Value}{customer.IsEmpty}{CustomerId.Empty}{InvoiceId.New()}{CouponId.New().Value}{ShipmentId.Empty}";
    }

    /// <summary>Touches every generated member, so a missing one is a compile error rather than a silent gap.</summary>
    public static string Exercise()
    {
        var user = UserId.New();
        var parsed = UserId.Parse(user.ToString());
        var ok = UserId.TryParse(user.ToString(), out var tried);
        var ordered = user.CompareTo(parsed) + (user < parsed ? 1 : 0) + (user == tried ? 1 : 0) + (UserId.FromGuid(user.AsGuid()) == user ? 1 : 0);
        var session = SessionId.New();
        return $"{ok}{ordered}{user.Value}{user.IsEmpty}{session.Value}{EventId.New()}{OrderId.Empty}{PlainStruct.New()}{MutableStruct.New()}{ClassUsage()}";
    }
}
