using TypedIds.Internal;

namespace TypedIds.Tests.Internal;

public class UuidTextTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    [Fact]
    public void Format_writes_prefix_then_lowercase_hex_without_hyphens()
    {
        Assert.Equal("usr_c171ad2dbe954ebba0f8ac3eabf88a51", TypedIdSupport.FormatUuid("usr_", Sample));
    }

    [Fact]
    public void Format_without_a_prefix_is_just_the_hex()
    {
        Assert.Equal("c171ad2dbe954ebba0f8ac3eabf88a51", TypedIdSupport.FormatUuid(string.Empty, Sample));
    }

    [Fact]
    public void Format_handles_a_long_prefix()
    {
        var prefix = new string('p', 300);

        var text = TypedIdSupport.FormatUuid(prefix, Sample);

        Assert.Equal(prefix + "c171ad2dbe954ebba0f8ac3eabf88a51", text);
        Assert.True(TypedIdSupport.TryParseUuid(text, prefix, out var parsed));
        Assert.Equal(Sample, parsed);
    }

    [Theory]
    [InlineData("usr_c171ad2dbe954ebba0f8ac3eabf88a51")]
    [InlineData("usr_C171AD2DBE954EBBA0F8AC3EABF88A51")]
    public void TryParse_accepts_either_case(string text)
    {
        Assert.True(TypedIdSupport.TryParseUuid(text, "usr_", out var value));
        Assert.Equal(Sample, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("c171ad2dbe954ebba0f8ac3eabf88a51")]                 // missing prefix
    [InlineData("ord_c171ad2dbe954ebba0f8ac3eabf88a51")]             // wrong prefix
    [InlineData("USR_c171ad2dbe954ebba0f8ac3eabf88a51")]             // prefix is case-sensitive
    [InlineData("usr_c171ad2dbe954ebba0f8ac3eabf88a5")]              // too short
    [InlineData("usr_c171ad2dbe954ebba0f8ac3eabf88a511")]            // too long
    [InlineData("usr_c171ad2d-be95-4ebb-a0f8-ac3eabf88a51")]         // hyphenated form is not accepted
    [InlineData("usr_c171ad2dbe954ebba0f8ac3eabf88a5g")]             // not hex
    public void TryParse_rejects_text_that_is_not_an_id(string? text)
    {
        Assert.False(TypedIdSupport.TryParseUuid(text, "usr_", out var value));
        Assert.Equal(default, value);
    }

    [Fact]
    public void Empty_guid_round_trips()
    {
        var text = TypedIdSupport.FormatUuid("usr_", default);

        Assert.Equal("usr_00000000000000000000000000000000", text);
        Assert.True(TypedIdSupport.TryParseUuid(text, "usr_", out var value));
        Assert.Equal(default, value);
    }
}
