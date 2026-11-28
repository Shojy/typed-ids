using TypedIds.Internal;
using TypedIds.Tests.Fixtures;

namespace TypedIds.Tests;

public class GuidConversionTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    [Fact]
    public void A_guid_from_another_system_becomes_an_id_with_the_documented_text()
    {
        var id = UserId.FromGuid(Sample);

        Assert.Equal("usr_c171ad2dbe954ebba0f8ac3eabf88a51", id.ToString());
        Assert.Equal(Sample, id.AsGuid());
        Assert.Equal("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51", id.AsGuid().ToString());
        Assert.Equal(id, UserId.Parse("usr_c171ad2dbe954ebba0f8ac3eabf88a51"));
    }

    [Fact]
    public void FromGuid_and_AsGuid_round_trip_for_every_guid_backed_kind()
    {
        var guid = Guid.NewGuid();

        Assert.Equal(guid, UserId.FromGuid(guid).AsGuid());            // record struct, UUIDv7
        Assert.Equal(guid, OrderId.FromGuid(guid).AsGuid());           // record struct, UUIDv4
        Assert.Equal(guid, EventId.FromGuid(guid).AsGuid());           // record struct, ULID
        Assert.Equal(guid, AccountId.FromGuid(guid).AsGuid());         // readonly struct
        Assert.Equal(guid, JobId.FromGuid(guid).AsGuid());             // struct that is not readonly
        Assert.Equal(guid, CustomerId.FromGuid(guid).AsGuid());        // class
        Assert.Equal(guid, InvoiceId.FromGuid(guid).AsGuid());         // record class, ULID
        Assert.Equal(guid, ShipmentId.FromGuid(guid).AsGuid());        // record class, UUIDv4
        Assert.Equal(guid, UnprefixedClassId.FromGuid(guid).AsGuid()); // class, ULID, no prefix
    }

    [Fact]
    public void FromGuid_is_the_same_as_the_constructor_and_AsGuid_is_the_same_as_Value()
    {
        var guid = Guid.NewGuid();

        Assert.Equal(new UserId(guid), UserId.FromGuid(guid));
        Assert.Equal(new CustomerId(guid), CustomerId.FromGuid(guid));
        Assert.Equal(new InvoiceId(guid), InvoiceId.FromGuid(guid));

        var created = UserId.New();
        Assert.Equal(created.Value, created.AsGuid());
        var createdClass = CustomerId.New();
        Assert.Equal(createdClass.Value, createdClass.AsGuid());
    }

    [Fact]
    public void Uuid_ids_keep_their_version_in_the_guid()
    {
        Assert.Equal('7', UserId.New().AsGuid().ToString("N")[12]);
        Assert.Equal('4', OrderId.New().AsGuid().ToString("N")[12]);
        Assert.Equal('7', CustomerId.New().AsGuid().ToString("N")[12]);
        Assert.Equal('4', ShipmentId.New().AsGuid().ToString("N")[12]);
    }

    [Fact]
    public void The_text_of_a_uuid_id_is_the_prefix_then_the_guid_in_N_format()
    {
        var guid = Guid.NewGuid();

        Assert.Equal("usr_" + guid.ToString("N"), UserId.FromGuid(guid).ToString());
        Assert.Equal("ord_" + guid.ToString("N"), OrderId.FromGuid(guid).ToString());
        Assert.Equal("cus_" + guid.ToString("N"), CustomerId.FromGuid(guid).ToString());
        Assert.Equal("shp_" + guid.ToString("N"), ShipmentId.FromGuid(guid).ToString());
    }

    [Fact]
    public void Any_guid_is_accepted_whatever_its_version()
    {
        // A UserId is generated as UUIDv7, but an ID from another system can be any version. Nothing is checked.
        Assert.False(UserId.FromGuid(Guid.NewGuid()).IsEmpty);
        Assert.False(CustomerId.FromGuid(Guid.NewGuid()).IsEmpty);
        Assert.Equal(36, UserId.FromGuid(Guid.NewGuid()).ToString().Length);
    }

    [Fact]
    public void The_empty_guid_is_the_empty_id()
    {
        Assert.True(UserId.FromGuid(Guid.Empty).IsEmpty);
        Assert.Equal(default, UserId.FromGuid(Guid.Empty));
        Assert.Equal(Guid.Empty, default(UserId).AsGuid());

        Assert.True(CustomerId.FromGuid(Guid.Empty).IsEmpty);
        Assert.Equal(CustomerId.Empty, CustomerId.FromGuid(Guid.Empty));
        Assert.Equal(Guid.Empty, CustomerId.Empty.AsGuid());
    }

    // ---- ULID -----------------------------------------------------------------------------------------------------

    [Fact]
    public void A_ulid_guid_has_the_ulid_bytes_in_order_in_its_N_format()
    {
        // 01ARYZ6S41 is the 48-bit millisecond timestamp 1469918176385, so the first 12 hex digits must be that number.
        var id = EventId.Parse("evt_01ARYZ6S41TSV4RRFFQ69G5FAV");

        Assert.Equal(1469918176385L.ToString("x12", System.Globalization.CultureInfo.InvariantCulture), id.AsGuid().ToString("N").Substring(0, 12));
    }

    [Fact]
    public void A_new_ulid_carries_the_current_time_at_the_front_of_its_guid()
    {
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var timestamp = Convert.ToInt64(EventId.New().AsGuid().ToString("N").Substring(0, 12), 16);

        Assert.InRange(timestamp, before, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 1);
    }

    [Fact]
    public void AsGuid_of_a_ulid_is_the_guid_its_text_decodes_to_and_FromGuid_reverses_it()
    {
        var id = EventId.New();

        Assert.True(TypedIdSupport.TryParseUlid(id.ToString(), EventId.Prefix, out var decoded));
        Assert.Equal(decoded, id.AsGuid());
        Assert.Equal(id, EventId.FromGuid(decoded));
        Assert.Equal(id.ToString(), EventId.FromGuid(id.AsGuid()).ToString());
    }

    [Fact]
    public void Ulid_guids_sort_in_creation_order_when_compared_as_text()
    {
        var guids = Enumerable.Range(0, 1000).Select(_ => EventId.New().AsGuid().ToString("N")).ToList();

        Assert.Equal(guids, guids.OrderBy(text => text, StringComparer.Ordinal).ToList());
    }

    // ---- Nano ID --------------------------------------------------------------------------------------------------

    [Fact]
    public void A_nano_id_has_no_guid_so_it_has_neither_member()
    {
        foreach (var type in new[] { typeof(SessionId), typeof(ApiKeyId), typeof(TokenId), typeof(CouponId) })
        {
            Assert.Null(type.GetMethod("FromGuid"));
            Assert.Null(type.GetMethod("AsGuid"));
        }
    }
}
