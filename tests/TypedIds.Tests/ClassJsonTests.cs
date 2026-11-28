using System.Text.Json;
using TypedIds.Tests.Fixtures;

namespace TypedIds.Tests;

public class ClassJsonTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    [Fact]
    public void A_class_id_is_written_as_a_json_string_with_its_prefix()
    {
        Assert.Equal("\"cus_c171ad2dbe954ebba0f8ac3eabf88a51\"", JsonSerializer.Serialize(new CustomerId(Sample)));
        Assert.Equal("\"shp_c171ad2dbe954ebba0f8ac3eabf88a51\"", JsonSerializer.Serialize(new ShipmentId(Sample)));
        Assert.Equal("\"cpn_V1StGXR8_Z5jdHi6B-myT\"", JsonSerializer.Serialize(new CouponId("V1StGXR8_Z5jdHi6B-myT")));
    }

    [Fact]
    public void A_class_id_reads_back_from_a_json_string()
    {
        Assert.Equal(new CustomerId(Sample), JsonSerializer.Deserialize<CustomerId>("\"cus_c171ad2dbe954ebba0f8ac3eabf88a51\""));
        Assert.Equal(new TokenId("V1StGXR8_Z5jdHi6B-myT"), JsonSerializer.Deserialize<TokenId>("\"tkn_V1StGXR8_Z5jdHi6B-myT\""));
    }

    [Fact]
    public void Class_ids_round_trip_as_properties_list_items_and_dictionary_keys()
    {
        var customer = CustomerId.New();
        var order = new ClassOrder(
            customer,
            InvoiceId.New(),
            CouponId.New(),
            ReferredBy: CustomerId.New(),
            Shipments: new List<ShipmentId> { ShipmentId.New(), ShipmentId.New() },
            Notes: new Dictionary<CustomerId, string> { [customer] = "first", [CustomerId.New()] = "second" });

        var json = JsonSerializer.Serialize(order);
        var back = JsonSerializer.Deserialize<ClassOrder>(json)!;

        Assert.Equal(order.Customer, back.Customer);
        Assert.Equal(order.Invoice, back.Invoice);
        Assert.Equal(order.Coupon, back.Coupon);
        Assert.Equal(order.ReferredBy, back.ReferredBy);
        Assert.Equal(order.Shipments, back.Shipments);
        Assert.Equal(order.Notes, back.Notes);
    }

    [Fact]
    public void A_null_class_id_is_json_null_both_ways()
    {
        var order = new ClassOrder(CustomerId.New(), InvoiceId.New(), CouponId.New(), null, new(), new());

        var json = JsonSerializer.Serialize(order);

        Assert.Contains("\"ReferredBy\":null", json);
        Assert.Null(JsonSerializer.Deserialize<ClassOrder>(json)!.ReferredBy);
        Assert.Equal("null", JsonSerializer.Serialize<CustomerId?>(null));
        Assert.Null(JsonSerializer.Deserialize<CustomerId>("null"));
    }

    [Fact]
    public void A_class_id_with_the_wrong_prefix_is_rejected()
    {
        var error = Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<CustomerId>("\"ord_c171ad2dbe954ebba0f8ac3eabf88a51\""));

        Assert.Contains("CustomerId", error.Message);
    }

    [Theory]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("{}")]
    public void A_json_value_that_is_not_a_string_is_rejected(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CustomerId>(json));
    }

    [Fact]
    public void A_dictionary_key_with_the_wrong_prefix_is_rejected()
    {
        Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<Dictionary<CustomerId, int>>("{\"ord_c171ad2dbe954ebba0f8ac3eabf88a51\":1}"));
    }

    [Fact]
    public void Dictionary_keys_are_written_with_the_prefix()
    {
        var json = JsonSerializer.Serialize(new Dictionary<CustomerId, int> { [new CustomerId(Sample)] = 1 });

        Assert.Equal("{\"cus_c171ad2dbe954ebba0f8ac3eabf88a51\":1}", json);
    }

    [Fact]
    public void The_empty_class_id_round_trips()
    {
        Assert.Equal(CustomerId.Empty, JsonSerializer.Deserialize<CustomerId>(JsonSerializer.Serialize(CustomerId.Empty)));
        Assert.Equal(CouponId.Empty, JsonSerializer.Deserialize<CouponId>(JsonSerializer.Serialize(CouponId.Empty)));
    }

#if NET8_0_OR_GREATER
    [Fact]
    public void Class_ids_work_with_System_Text_Json_source_generation_when_they_carry_the_attribute()
    {
        var order = new SourceGenOrder(SourceGenCustomerId.New(), SourceGenTokenId.New(), null);

        var json = JsonSerializer.Serialize(order, SourceGenJsonContext.Default.SourceGenOrder);
        var back = JsonSerializer.Deserialize(json, SourceGenJsonContext.Default.SourceGenOrder)!;

        Assert.Equal(order.Customer, back.Customer);
        Assert.Equal(order.Token, back.Token);
        Assert.Null(back.Referrer);
        Assert.Contains(order.Customer.ToString(), json, StringComparison.Ordinal);
    }
#endif
}

internal sealed record ClassOrder(
    CustomerId Customer,
    InvoiceId Invoice,
    CouponId Coupon,
    CustomerId? ReferredBy,
    List<ShipmentId> Shipments,
    Dictionary<CustomerId, string> Notes);

#if NET8_0_OR_GREATER
// The System.Text.Json generator only sees attributes written in the ID author's own source. For a class that is
// the only thing that stops it building the ID with a constructor it does not have. See SourceGenIds.
internal sealed record SourceGenOrder(SourceGenCustomerId Customer, SourceGenTokenId Token, SourceGenCustomerId? Referrer);

[System.Text.Json.Serialization.JsonSerializable(typeof(SourceGenOrder))]
internal sealed partial class SourceGenJsonContext : System.Text.Json.Serialization.JsonSerializerContext
{
}
#endif
