using System;

namespace TypedIds.Internal;

/// <summary>
/// Converts between <see cref="Guid"/> and 16 bytes in <em>big-endian</em> order, which is the order the text form uses.
/// A UUIDv7 or ULID then sorts by creation time whether compared as bytes, as hex text or through this class.
/// </summary>
internal static class GuidBytes
{
    /// <summary>Writes the 16 bytes, most significant first, matching the "N" text form.</summary>
    public static void WriteBigEndian(Guid value, Span<byte> destination)
    {
#if NETSTANDARD2_0
        ReadOnlySpan<byte> little = value.ToByteArray();
#else
        Span<byte> little = stackalloc byte[16];
        value.TryWriteBytes(little);
#endif
        // Guid's byte form is little-endian for the first three groups only.
        destination[0] = little[3];
        destination[1] = little[2];
        destination[2] = little[1];
        destination[3] = little[0];
        destination[4] = little[5];
        destination[5] = little[4];
        destination[6] = little[7];
        destination[7] = little[6];
        for (var i = 8; i < 16; i++)
        {
            destination[i] = little[i];
        }
    }

    /// <summary>Builds a <see cref="Guid"/> from 16 big-endian bytes.</summary>
    public static Guid FromBigEndian(ReadOnlySpan<byte> b)
    {
        return new Guid(
            (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3],
            (short)((b[4] << 8) | b[5]),
            (short)((b[6] << 8) | b[7]),
            b[8], b[9], b[10], b[11], b[12], b[13], b[14], b[15]);
    }

    /// <summary>
    /// Compares as unsigned big-endian bytes. <see cref="Guid.CompareTo(Guid)"/> is not used because older
    /// frameworks compare the 16-bit groups as signed numbers, which would order some IDs wrongly.
    /// </summary>
    public static int Compare(Guid x, Guid y)
    {
        Span<byte> a = stackalloc byte[16];
        Span<byte> b = stackalloc byte[16];
        WriteBigEndian(x, a);
        WriteBigEndian(y, b);
        return Math.Sign(a.SequenceCompareTo(b));
    }
}
