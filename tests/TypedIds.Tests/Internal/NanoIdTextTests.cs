using TypedIds.Internal;

namespace TypedIds.Tests.Internal;

public class NanoIdTextTests
{
    private const string Sample = "V1StGXR8_Z5jdHi6B-myT";

    [Fact]
    public void Generated_ids_are_21_characters_from_the_url_safe_alphabet()
    {
        for (var i = 0; i < 1000; i++)
        {
            var id = TypedIdSupport.NewNanoId();

            Assert.Equal(21, id.Length);
            Assert.True(TypedIdSupport.IsValidNanoId(id), id);
        }
    }

    [Fact]
    public void Generated_ids_do_not_repeat()
    {
        var ids = Enumerable.Range(0, 20_000).Select(_ => TypedIdSupport.NewNanoId()).ToHashSet();

        Assert.Equal(20_000, ids.Count);
    }

    [Fact]
    public void Every_alphabet_character_turns_up()
    {
        var seen = new HashSet<char>();
        for (var i = 0; i < 2000; i++)
        {
            foreach (var c in TypedIdSupport.NewNanoId())
            {
                seen.Add(c);
            }
        }

        Assert.Equal(64, seen.Count);
    }

    [Fact]
    public void Format_and_parse_round_trip_with_a_prefix()
    {
        var text = TypedIdSupport.FormatNanoId("usr_", Sample);

        Assert.Equal("usr_V1StGXR8_Z5jdHi6B-myT", text);
        Assert.True(TypedIdSupport.TryParseNanoId(text, "usr_", out var value));
        Assert.Equal(Sample, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("V1StGXR8_Z5jdHi6B-myT")]                // missing prefix
    [InlineData("ord_V1StGXR8_Z5jdHi6B-myT")]            // wrong prefix
    [InlineData("usr_V1StGXR8_Z5jdHi6B-my")]             // too short
    [InlineData("usr_V1StGXR8_Z5jdHi6B-myTT")]           // too long
    [InlineData("usr_V1StGXR8_Z5jdHi6B-my!")]            // character outside the alphabet
    [InlineData("usr_V1StGXR8_Z5jdHi6B myT")]
    public void TryParse_rejects_text_that_is_not_an_id(string? text)
    {
        Assert.False(TypedIdSupport.TryParseNanoId(text, "usr_", out var value));
        Assert.Equal(TypedIdSupport.EmptyNanoId, value);
    }

    [Fact]
    public void Prefix_may_use_the_same_characters_as_the_id()
    {
        // The prefix is stripped by length and content, so an underscore in the prefix is not ambiguous.
        Assert.True(TypedIdSupport.TryParseNanoId("a_b_V1StGXR8_Z5jdHi6B-myT", "a_b_", out var value));
        Assert.Equal(Sample, value);
    }

    [Fact]
    public void RequireNanoId_returns_valid_values_and_throws_for_others()
    {
        Assert.Equal(Sample, TypedIdSupport.RequireNanoId(Sample, "value"));
        Assert.Throws<ArgumentNullException>(() => TypedIdSupport.RequireNanoId(null!, "value"));
        Assert.Throws<ArgumentException>(() => TypedIdSupport.RequireNanoId("short", "value"));
    }

    [Fact]
    public void Empty_nano_id_is_valid_so_default_can_round_trip()
    {
        Assert.Equal(21, TypedIdSupport.EmptyNanoId.Length);
        Assert.True(TypedIdSupport.IsValidNanoId(TypedIdSupport.EmptyNanoId));
    }

    [Fact]
    public void CompareNanoIds_is_ordinal()
    {
        Assert.True(TypedIdSupport.CompareNanoIds("A", "a") < 0);
        Assert.True(TypedIdSupport.CompareNanoIds("b", "a") > 0);
        Assert.Equal(0, TypedIdSupport.CompareNanoIds("a", "a"));
    }
}
