using System.ComponentModel;
using TypedIds.ComponentModel;
using TypedIds.Tests.Fixtures;

namespace TypedIds.Tests;

public class TypeConverterTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    private static TypeConverter For<T>() => TypeDescriptor.GetConverter(typeof(T));

    [Fact]
    public void Every_kind_of_id_is_given_the_typed_id_converter()
    {
        Assert.IsType<TypedIdTypeConverter<UserId>>(For<UserId>());        // record struct, UUIDv7
        Assert.IsType<TypedIdTypeConverter<EventId>>(For<EventId>());      // record struct, ULID
        Assert.IsType<TypedIdTypeConverter<SessionId>>(For<SessionId>());  // record struct, Nano ID
        Assert.IsType<TypedIdTypeConverter<AccountId>>(For<AccountId>());  // plain struct
        Assert.IsType<TypedIdTypeConverter<CustomerId>>(For<CustomerId>());  // class
        Assert.IsType<TypedIdTypeConverter<InvoiceId>>(For<InvoiceId>());    // record class
    }

    [Fact]
    public void An_id_is_read_from_its_string_form()
    {
        Assert.Equal(new UserId(Sample), For<UserId>().ConvertFromInvariantString("usr_c171ad2dbe954ebba0f8ac3eabf88a51"));
        Assert.Equal(new SessionId("V1StGXR8_Z5jdHi6B-myT"), For<SessionId>().ConvertFromInvariantString("ses_V1StGXR8_Z5jdHi6B-myT"));
        Assert.Equal(new CustomerId(Sample), For<CustomerId>().ConvertFromInvariantString("cus_c171ad2dbe954ebba0f8ac3eabf88a51"));
        Assert.Equal(new TokenId("V1StGXR8_Z5jdHi6B-myT"), For<TokenId>().ConvertFromInvariantString("tkn_V1StGXR8_Z5jdHi6B-myT"));
    }

    [Fact]
    public void An_id_is_written_as_its_string_form()
    {
        Assert.Equal("usr_c171ad2dbe954ebba0f8ac3eabf88a51", For<UserId>().ConvertToInvariantString(new UserId(Sample)));
        Assert.Equal("cus_c171ad2dbe954ebba0f8ac3eabf88a51", For<CustomerId>().ConvertToInvariantString(new CustomerId(Sample)));
    }

    [Fact]
    public void Every_backing_round_trips_through_text()
    {
        var user = UserId.New();
        var order = OrderId.New();
        var evt = EventId.New();
        var session = SessionId.New();
        var customer = CustomerId.New();
        var invoice = InvoiceId.New();
        var coupon = CouponId.New();

        Assert.Equal(user, For<UserId>().ConvertFromInvariantString(user.ToString()));
        Assert.Equal(order, For<OrderId>().ConvertFromInvariantString(order.ToString()));
        Assert.Equal(evt, For<EventId>().ConvertFromInvariantString(evt.ToString()));
        Assert.Equal(session, For<SessionId>().ConvertFromInvariantString(session.ToString()));
        Assert.Equal(customer, For<CustomerId>().ConvertFromInvariantString(customer.ToString()));
        Assert.Equal(invoice, For<InvoiceId>().ConvertFromInvariantString(invoice.ToString()));
        Assert.Equal(coupon, For<CouponId>().ConvertFromInvariantString(coupon.ToString()));
    }

    [Fact]
    public void White_space_around_the_text_is_ignored()
    {
        Assert.Equal(new UserId(Sample), For<UserId>().ConvertFromInvariantString("  usr_c171ad2dbe954ebba0f8ac3eabf88a51\t"));
    }

    [Fact]
    public void An_id_with_the_wrong_prefix_is_rejected_rather_than_read_into_the_wrong_type()
    {
        var error = Assert.Throws<FormatException>(() => For<UserId>().ConvertFromInvariantString("ord_c171ad2dbe954ebba0f8ac3eabf88a51"));

        Assert.Contains("UserId", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("usr_")]
    [InlineData("usr_not-an-id")]
    [InlineData("c171ad2dbe954ebba0f8ac3eabf88a51")]
    [InlineData("usr_c171ad2dbe954ebba0f8ac3eabf88a5")]
    public void Text_that_is_not_an_id_is_rejected(string text)
    {
        Assert.Throws<FormatException>(() => For<UserId>().ConvertFromInvariantString(text));
        Assert.Throws<FormatException>(() => For<CustomerId>().ConvertFromInvariantString(text));
    }

    [Fact]
    public void Only_text_is_converted()
    {
        var converter = For<UserId>();

        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.True(converter.CanConvertTo(typeof(string)));
        Assert.False(converter.CanConvertFrom(typeof(Guid)));
        Assert.False(converter.CanConvertFrom(typeof(int)));
        Assert.Throws<NotSupportedException>(() => converter.ConvertFrom(Sample));
    }

    [Fact]
    public void An_id_that_disables_the_type_converter_has_none()
    {
        Assert.False(For<NoConverterId>().CanConvertFrom(typeof(string)));
        Assert.False(For<NoConverterClassId>().CanConvertFrom(typeof(string)));
        Assert.IsNotType<TypedIdTypeConverter<NoConverterId>>(For<NoConverterId>());
        Assert.Empty(typeof(NoConverterId).GetCustomAttributes(typeof(TypeConverterAttribute), inherit: false));
    }

    [Fact]
    public void Disabling_the_type_converter_leaves_the_rest_of_the_id_alone()
    {
        var id = NoConverterId.New();

        Assert.Equal(id, NoConverterId.Parse(id.ToString()));
        Assert.Matches("^nco_[0-9a-f]{32}$", id.ToString());
        Assert.Equal(id, System.Text.Json.JsonSerializer.Deserialize<NoConverterId>(System.Text.Json.JsonSerializer.Serialize(id)));
    }

    [Fact]
    public void Setting_the_property_to_false_is_the_same_as_leaving_it_out()
    {
        Assert.IsType<TypedIdTypeConverter<ExplicitConverterId>>(For<ExplicitConverterId>());
    }

    [Fact]
    public void An_optional_id_reads_empty_text_as_null_and_anything_else_as_the_id()
    {
        var converter = For<UserId?>();

        Assert.Null(converter.ConvertFromInvariantString(""));
        Assert.Equal(new UserId(Sample), converter.ConvertFromInvariantString("usr_c171ad2dbe954ebba0f8ac3eabf88a51"));
    }
}
