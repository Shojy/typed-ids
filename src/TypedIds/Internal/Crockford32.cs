using System;

namespace TypedIds.Internal;

/// <summary>
/// Crockford base 32, the alphabet ULID uses: digits and letters without I, L, O and U.
/// Output is lowercase. Input may be either case. The look-alike aliases (I, L, O) are rejected.
/// </summary>
internal static class Crockford32
{
    /// <summary>A 128-bit value is 26 characters: 3 bits in the first, then 5 bits in each of the other 25.</summary>
    public const int Length128 = 26;

    private const string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz";
    private static readonly sbyte[] Values = BuildTable();

    public static void Encode128(ReadOnlySpan<byte> bytes, Span<char> destination)
    {
        destination[0] = Alphabet[ReadBits(bytes, 0, 3)];
        for (var i = 1; i < Length128; i++)
        {
            destination[i] = Alphabet[ReadBits(bytes, 3 + (5 * (i - 1)), 5)];
        }
    }

    public static bool TryDecode128(ReadOnlySpan<char> text, Span<byte> destination)
    {
        if (text.Length != Length128)
        {
            return false;
        }

        destination.Clear();

        for (var i = 0; i < Length128; i++)
        {
            var value = ValueOf(text[i]);
            if (value < 0)
            {
                return false;
            }

            if (i == 0)
            {
                // Only 3 bits remain in the first character. Anything above 7 would overflow 128 bits.
                if (value > 7)
                {
                    return false;
                }

                WriteBits(destination, 0, 3, value);
            }
            else
            {
                WriteBits(destination, 3 + (5 * (i - 1)), 5, value);
            }
        }

        return true;
    }

    private static int ValueOf(char c) => c < Values.Length ? Values[c] : -1;

    private static int ReadBits(ReadOnlySpan<byte> bytes, int bitOffset, int count)
    {
        var result = 0;
        for (var k = 0; k < count; k++)
        {
            var index = bitOffset + k;
            var bit = (bytes[index >> 3] >> (7 - (index & 7))) & 1;
            result = (result << 1) | bit;
        }

        return result;
    }

    private static void WriteBits(Span<byte> bytes, int bitOffset, int count, int value)
    {
        for (var k = 0; k < count; k++)
        {
            var bit = (value >> (count - 1 - k)) & 1;
            var index = bitOffset + k;
            bytes[index >> 3] |= (byte)(bit << (7 - (index & 7)));
        }
    }

    private static sbyte[] BuildTable()
    {
        var table = new sbyte[128];
        for (var i = 0; i < table.Length; i++)
        {
            table[i] = -1;
        }

        for (var i = 0; i < Alphabet.Length; i++)
        {
            var c = Alphabet[i];
            table[c] = (sbyte)i;
            table[char.ToUpperInvariant(c)] = (sbyte)i;
        }

        return table;
    }
}
