using System.Numerics;
using TypedIds.Internal;

namespace TypedIds.Tests.Internal;

public class UlidTextTests
{
    [Fact]
    public void Known_ulid_decodes_to_its_documented_timestamp()
    {
        // From the ULID specification's examples: the first ten characters are a 48-bit millisecond timestamp.
        Assert.True(TypedIdSupport.TryParseUlid("01ARYZ6S41TSV4RRFFQ69G5FAV", string.Empty, out var value));

        Span<byte> bytes = stackalloc byte[16];
        GuidBytes.WriteBigEndian(value, bytes);
        long milliseconds = 0;
        for (var i = 0; i < 6; i++)
        {
            milliseconds = (milliseconds << 8) | bytes[i];
        }

        Assert.Equal(1469918176385L, milliseconds);
    }

    [Fact]
    public void Format_is_lowercase_and_round_trips_the_known_ulid()
    {
        Assert.True(TypedIdSupport.TryParseUlid("01ARYZ6S41TSV4RRFFQ69G5FAV", string.Empty, out var value));

        Assert.Equal("01aryz6s41tsv4rrffq69g5fav", TypedIdSupport.FormatUlid(string.Empty, value));
    }

    [Fact]
    public void Format_matches_an_independent_base32_calculation()
    {
        var random = new Random(99);
        for (var i = 0; i < 200; i++)
        {
            var bytes = new byte[16];
            random.NextBytes(bytes);
            var value = GuidBytes.FromBigEndian(bytes);

            Assert.Equal(IndependentEncode(bytes), TypedIdSupport.FormatUlid(string.Empty, value));
        }
    }

    [Fact]
    public void Format_includes_the_prefix()
    {
        Assert.True(TypedIdSupport.TryParseUlid("01ARYZ6S41TSV4RRFFQ69G5FAV", string.Empty, out var value));

        Assert.Equal("evt_01aryz6s41tsv4rrffq69g5fav", TypedIdSupport.FormatUlid("evt_", value));
        Assert.True(TypedIdSupport.TryParseUlid("evt_01ARYZ6S41TSV4RRFFQ69G5FAV", "evt_", out var parsed));
        Assert.Equal(value, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("01ARYZ6S41TSV4RRFFQ69G5FA")]        // 25 characters
    [InlineData("01ARYZ6S41TSV4RRFFQ69G5FAVV")]      // 27 characters
    [InlineData("81ARYZ6S41TSV4RRFFQ69G5FAV")]       // first character above 7 overflows 128 bits
    [InlineData("01ARYZ6S41TSV4RRFFQ69G5FAU")]       // U is not in the alphabet
    [InlineData("01ARYZ6S41TSV4RRFFQ69G5FAI")]       // aliases are rejected
    [InlineData("01ARYZ6S41TSV4RRFFQ69G5FA-")]
    public void TryParse_rejects_text_that_is_not_a_ulid(string? text)
    {
        Assert.False(TypedIdSupport.TryParseUlid(text, string.Empty, out var value));
        Assert.Equal(default, value);
    }

    [Fact]
    public void Empty_and_maximum_values_round_trip()
    {
        Assert.Equal("00000000000000000000000000", TypedIdSupport.FormatUlid(string.Empty, default));

        var max = GuidBytes.FromBigEndian(Enumerable.Repeat((byte)0xFF, 16).ToArray());
        var text = TypedIdSupport.FormatUlid(string.Empty, max);

        Assert.Equal("7zzzzzzzzzzzzzzzzzzzzzzzzz", text);
        Assert.True(TypedIdSupport.TryParseUlid(text, string.Empty, out var parsed));
        Assert.Equal(max, parsed);
    }

    private static string IndependentEncode(byte[] bigEndian)
    {
        const string alphabet = "0123456789abcdefghjkmnpqrstvwxyz";
        var number = TestHelpers.ToBigInteger(bigEndian);
        var chars = new char[26];
        for (var i = 25; i >= 0; i--)
        {
            chars[i] = alphabet[(int)(number % 32)];
            number /= 32;
        }

        return new string(chars);
    }
}
