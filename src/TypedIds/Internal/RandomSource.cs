using System;
using System.Security.Cryptography;

namespace TypedIds.Internal;

/// <summary>Cryptographically strong random bytes on every target framework.</summary>
internal static class RandomSource
{
#if NETSTANDARD2_0
    // RandomNumberGenerator.Fill(Span<byte>) does not exist here. The instance methods are thread-safe.
    private static readonly RandomNumberGenerator Generator = RandomNumberGenerator.Create();

    public static void Fill(Span<byte> buffer)
    {
        var bytes = new byte[buffer.Length];
        Generator.GetBytes(bytes);
        bytes.CopyTo(buffer);
    }
#else
    public static void Fill(Span<byte> buffer) => RandomNumberGenerator.Fill(buffer);
#endif
}
