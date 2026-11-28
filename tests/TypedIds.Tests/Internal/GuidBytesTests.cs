using TypedIds.Internal;

namespace TypedIds.Tests.Internal;

public class GuidBytesTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    [Fact]
    public void WriteBigEndian_matches_the_order_of_the_text_form()
    {
        Span<byte> bytes = stackalloc byte[16];

        GuidBytes.WriteBigEndian(Sample, bytes);

        Assert.Equal("c171ad2dbe954ebba0f8ac3eabf88a51", TestHelpers.ToLowerHex(bytes));
    }

    [Fact]
    public void FromBigEndian_round_trips()
    {
        Span<byte> bytes = stackalloc byte[16];
        GuidBytes.WriteBigEndian(Sample, bytes);

        Assert.Equal(Sample, GuidBytes.FromBigEndian(bytes));
    }

    [Fact]
    public void Compare_orders_by_unsigned_big_endian_bytes()
    {
        // The second group of 0x8000 is negative as a signed 16-bit number. Older frameworks get this wrong in Guid.CompareTo.
        var low = new Guid("00000000-7fff-0000-0000-000000000000");
        var high = new Guid("00000000-8000-0000-0000-000000000000");

        Assert.True(GuidBytes.Compare(low, high) < 0);
        Assert.True(GuidBytes.Compare(high, low) > 0);
        Assert.Equal(0, GuidBytes.Compare(high, high));
    }

    [Fact]
    public void Compare_agrees_with_ordinal_comparison_of_the_hex_text()
    {
        var random = new Random(1234);
        for (var i = 0; i < 500; i++)
        {
            var x = RandomGuid(random);
            var y = RandomGuid(random);

            var expected = Math.Sign(string.CompareOrdinal(x.ToString("N"), y.ToString("N")));
            Assert.Equal(expected, GuidBytes.Compare(x, y));
        }
    }

    private static Guid RandomGuid(Random random)
    {
        var bytes = new byte[16];
        random.NextBytes(bytes);
        return new Guid(bytes);
    }
}
