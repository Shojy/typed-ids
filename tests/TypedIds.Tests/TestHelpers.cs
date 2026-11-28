using System.Numerics;

namespace TypedIds.Tests;

/// <summary>Helpers that behave the same on every target framework, including .NET Framework 4.8.</summary>
internal static class TestHelpers
{
    // Convert.ToHexString does not exist on .NET Framework 4.8, which this project also targets.
#pragma warning disable CA1872
    public static string ToLowerHex(ReadOnlySpan<byte> bytes)
        => BitConverter.ToString(bytes.ToArray()).Replace("-", string.Empty).ToLowerInvariant();
#pragma warning restore CA1872

    /// <summary>Reads big-endian bytes as a non-negative number.</summary>
    public static BigInteger ToBigInteger(ReadOnlySpan<byte> bigEndian)
    {
        // BigInteger wants little-endian bytes, with a zero on the end to keep the sign positive.
        var littleEndian = new byte[bigEndian.Length + 1];
        for (var i = 0; i < bigEndian.Length; i++)
        {
            littleEndian[i] = bigEndian[bigEndian.Length - 1 - i];
        }

        return new BigInteger(littleEndian);
    }
}
