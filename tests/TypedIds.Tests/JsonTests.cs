using System.Text.Json;
using TypedIds.Tests.Fixtures;

namespace TypedIds.Tests;

public class JsonTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    [Fact]
    public void A_typed_id_is_written_as_a_json_string_with_its_prefix()
    {
        Assert.Equal("\"usr_c171ad2dbe954ebba0f8ac3eabf88a51\"", JsonSerializer.Serialize(new UserId(Sample)));
        Assert.Equal("\"ses_V1StGXR8_Z5jdHi6B-myT\"", JsonSerializer.Serialize(new SessionId("V1StGXR8_Z5jdHi6B-myT")));
    }

    [Fact]
    public void A_typed_id_reads_back_from_a_json_string()
    {
        Assert.Equal(new UserId(Sample), JsonSerializer.Deserialize<UserId>("\"usr_c171ad2dbe954ebba0f8ac3eabf88a51\""));
    }

    [Fact]
    public void Ids_round_trip_as_properties_list_items_dictionary_keys_and_nullables()
    {
        var user = UserId.New();
        var person = new Person(
            user,
            EventId.New(),
            SessionId.New(),
            UserId.New(),
            new List<OrderId> { OrderId.New(), OrderId.New() },
            new Dictionary<UserId, string> { [user] = "first", [UserId.New()] = "second" });

        var json = JsonSerializer.Serialize(person);
        var back = JsonSerializer.Deserialize<Person>(json)!;

        Assert.Equal(person.Id, back.Id);
        Assert.Equal(person.Event, back.Event);
        Assert.Equal(person.Session, back.Session);
        Assert.Equal(person.Manager, back.Manager);
        Assert.Equal(person.Orders, back.Orders);
        Assert.Equal(person.Notes, back.Notes);
    }

    [Fact]
    public void Dictionary_keys_are_written_with_the_prefix()
    {
        var json = JsonSerializer.Serialize(new Dictionary<UserId, int> { [new UserId(Sample)] = 1 });

        Assert.Equal("{\"usr_c171ad2dbe954ebba0f8ac3eabf88a51\":1}", json);
    }

    [Fact]
    public void A_null_nullable_id_is_json_null()
    {
        var json = JsonSerializer.Serialize(new Person(UserId.New(), EventId.New(), SessionId.New(), null, new(), new()));

        Assert.Contains("\"Manager\":null", json);
        Assert.Null(JsonSerializer.Deserialize<Person>(json)!.Manager);
    }

    [Fact]
    public void An_id_with_the_wrong_prefix_is_rejected_rather_than_read_into_the_wrong_type()
    {
        var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UserId>("\"ord_c171ad2dbe954ebba0f8ac3eabf88a51\""));

        Assert.Contains("UserId", error.Message);
    }

    [Theory]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("null")]
    public void A_json_value_that_is_not_a_string_is_rejected(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UserId>(json));
    }

    [Fact]
    public void A_dictionary_key_with_the_wrong_prefix_is_rejected()
    {
        Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<Dictionary<UserId, int>>("{\"ord_c171ad2dbe954ebba0f8ac3eabf88a51\":1}"));
    }

    [Fact]
    public void Every_backing_serialises_in_its_own_text_form()
    {
        Assert.Matches("^\"usr_[0-9a-f]{32}\"$", JsonSerializer.Serialize(UserId.New()));
        Assert.Matches("^\"ord_[0-9a-f]{32}\"$", JsonSerializer.Serialize(OrderId.New()));
        Assert.Matches("^\"evt_[0-9a-hjkmnp-tv-z]{26}\"$", JsonSerializer.Serialize(EventId.New()));
        Assert.Matches("^\"ses_[A-Za-z0-9_-]{21}\"$", JsonSerializer.Serialize(SessionId.New()));
    }

    [Fact]
    public void The_default_id_round_trips()
    {
        Assert.Equal(default, JsonSerializer.Deserialize<UserId>(JsonSerializer.Serialize(default(UserId))));
        Assert.Equal(default, JsonSerializer.Deserialize<SessionId>(JsonSerializer.Serialize(default(SessionId))));
    }

#if NET8_0_OR_GREATER
    [Fact]
    public void Ids_work_with_System_Text_Json_source_generation()
    {
        var person = new Person(UserId.New(), EventId.New(), SessionId.New(), null, new(), new());

        var json = JsonSerializer.Serialize(person, TypedIdJsonContext.Default.Person);
        var back = JsonSerializer.Deserialize(json, TypedIdJsonContext.Default.Person)!;

        Assert.Equal(person.Id, back.Id);
        Assert.Equal(person.Session, back.Session);
    }
#endif
}

internal sealed record Person(
    UserId Id,
    EventId Event,
    SessionId Session,
    UserId? Manager,
    List<OrderId> Orders,
    Dictionary<UserId, string> Notes);

#if NET8_0_OR_GREATER
// The System.Text.Json generator cannot see code another generator writes, so it does not know that the
// generated half of each ID carries [JsonConverter]. Without this list the IDs are written as {}.
[System.Text.Json.Serialization.JsonSourceGenerationOptions(Converters = new[]
{
    typeof(TypedIds.Json.TypedIdJsonConverter<UserId>),
    typeof(TypedIds.Json.TypedIdJsonConverter<EventId>),
    typeof(TypedIds.Json.TypedIdJsonConverter<SessionId>),
    typeof(TypedIds.Json.TypedIdJsonConverter<OrderId>),
})]
[System.Text.Json.Serialization.JsonSerializable(typeof(Person))]
[System.Text.Json.Serialization.JsonSerializable(typeof(UserId))]
internal sealed partial class TypedIdJsonContext : System.Text.Json.Serialization.JsonSerializerContext
{
}
#endif
