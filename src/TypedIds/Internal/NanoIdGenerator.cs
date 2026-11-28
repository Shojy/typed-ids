using System;

namespace TypedIds.Internal;

/// <summary>Creates Nano IDs: 21 characters from a 64-character URL-safe alphabet.</summary>
internal static class NanoIdGenerator
{
    public const int Length = 21;

    // The alphabet has exactly 64 characters, so masking a random byte with 63 picks each one equally often.
    private const string Alphabet = "_-0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static string Next()
    {
        Span<byte> random = stackalloc byte[Length];
        RandomSource.Fill(random);

        Span<char> chars = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            chars[i] = Alphabet[random[i] & 63];
        }

        return chars.ToString();
    }

    public static bool IsValidCharacter(char c)
        => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_' || c == '-';
}
