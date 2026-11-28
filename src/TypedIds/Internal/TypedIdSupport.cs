using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TypedIds.Internal;

/// <summary>
/// Entry points for code the source generator writes. Not intended to be called directly, and not covered by
/// compatibility guarantees: the generator and this class ship together in one package.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class TypedIdSupport
{
    /// <summary>The length of a Nano ID.</summary>
    public const int NanoIdLength = NanoIdGenerator.Length;

    /// <summary>The Nano ID that stands for "no ID": 21 zeros. It is what <c>default</c> reads as.</summary>
    public static readonly string EmptyNanoId = new string('0', NanoIdGenerator.Length);

    private const string HexDigits = "0123456789abcdef";

    // ---- Witnesses ----------------------------------------------------------------------------------------------

    /// <summary>
    /// Records the instance generic code may call the witness members on, and returns it. A generated class calls
    /// this from the initialiser of its <c>Empty</c> field. Structs do not need it, because <c>default</c> serves.
    /// </summary>
    /// <typeparam name="TId">The typed ID class.</typeparam>
    /// <param name="instance">An instance of the class. Its state is never read.</param>
    public static TId RegisterWitness<TId>(TId instance)
        where TId : class, ITypedId<TId>
    {
        WitnessHolder<TId>.Instance = instance;
        return instance;
    }

    /// <summary>
    /// The witness to call <see cref="ITypedId{TSelf}"/> members on: <c>default</c> for a struct, and the registered
    /// <c>Empty</c> instance for a class. It is returned as the interface, and cached, so a struct is boxed once.
    /// </summary>
    /// <remarks>
    /// <typeparamref name="TId"/> carries no constraint on purpose. The <c>System.Text.Json</c> source generator sees the
    /// ID before this generator has written its half, so a converter constrained to <c>ITypedId</c> would look invalid
    /// to it, and it would then try to build the class with a parameterless constructor that does not exist.
    /// </remarks>
    /// <typeparam name="TId">The typed ID.</typeparam>
    public static ITypedId<TId> GetWitness<TId>()
    {
        var witness = WitnessHolder<TId>.Instance;
        if (witness is not null)
        {
            return witness;
        }

        if (typeof(TId).IsValueType)
        {
            witness = (ITypedId<TId>)(object)default(TId)!;
            WitnessHolder<TId>.Instance = witness;
            return witness;
        }

        // The class registers itself in a static initialiser. Make sure it has run before looking.
        RuntimeHelpers.RunClassConstructor(typeof(TId).TypeHandle);
        return WitnessHolder<TId>.Instance ?? throw new InvalidOperationException(
            $"{typeof(TId)} is a class that implements ITypedId but did not register itself. Declare typed ID classes with [TypedId] so the generator writes them.");
    }

    private static class WitnessHolder<TId>
    {
        public static ITypedId<TId>? Instance;
    }

    // ---- Generation -------------------------------------------------------------------------------------------

    /// <summary>Creates a UUIDv7 that sorts after every earlier one from this process.</summary>
    public static Guid NewUuidV7() => UuidV7Generator.Shared.Next();

    /// <summary>Creates a random UUIDv4.</summary>
    public static Guid NewUuidV4() => Guid.NewGuid();

    /// <summary>Creates a ULID, held in a <see cref="Guid"/> in big-endian byte order.</summary>
    public static Guid NewUlid() => UlidGenerator.Shared.Next();

    /// <summary>Creates a 21 character Nano ID.</summary>
    public static string NewNanoId() => NanoIdGenerator.Next();

    // ---- UUID text: prefix + 32 lowercase hex digits ----------------------------------------------------------------

    /// <summary>Writes the prefix followed by 32 lowercase hex digits, without hyphens.</summary>
    public static string FormatUuid(string prefix, Guid value)
    {
        var length = prefix.Length + 32;
        Span<char> text = length <= 256 ? stackalloc char[length] : new char[length];
        prefix.AsSpan().CopyTo(text);

        Span<byte> bytes = stackalloc byte[16];
        GuidBytes.WriteBigEndian(value, bytes);

        var position = prefix.Length;
        for (var i = 0; i < bytes.Length; i++)
        {
            text[position++] = HexDigits[bytes[i] >> 4];
            text[position++] = HexDigits[bytes[i] & 0xF];
        }

        return text.ToString();
    }

    /// <summary>Reads the prefix followed by 32 hex digits in either case.</summary>
    public static bool TryParseUuid(string? text, string prefix, out Guid value)
    {
        value = default;
        if (text is null || text.Length != prefix.Length + 32 || !text.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[16];
        var position = prefix.Length;
        for (var i = 0; i < bytes.Length; i++)
        {
            var high = HexValue(text[position++]);
            var low = HexValue(text[position++]);
            if ((high | low) < 0)
            {
                return false;
            }

            bytes[i] = (byte)((high << 4) | low);
        }

        value = GuidBytes.FromBigEndian(bytes);
        return true;
    }

    // ---- ULID text: prefix + 26 lowercase Crockford base 32 characters ---------------------------------------------

    /// <summary>Writes the prefix followed by 26 lowercase Crockford base 32 characters.</summary>
    public static string FormatUlid(string prefix, Guid value)
    {
        var length = prefix.Length + Crockford32.Length128;
        Span<char> text = length <= 256 ? stackalloc char[length] : new char[length];
        prefix.AsSpan().CopyTo(text);

        Span<byte> bytes = stackalloc byte[16];
        GuidBytes.WriteBigEndian(value, bytes);
        Crockford32.Encode128(bytes, text.Slice(prefix.Length));

        return text.ToString();
    }

    /// <summary>Reads the prefix followed by 26 Crockford base 32 characters in either case.</summary>
    public static bool TryParseUlid(string? text, string prefix, out Guid value)
    {
        value = default;
        if (text is null || text.Length != prefix.Length + Crockford32.Length128 || !text.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[16];
        if (!Crockford32.TryDecode128(text.AsSpan(prefix.Length), bytes))
        {
            return false;
        }

        value = GuidBytes.FromBigEndian(bytes);
        return true;
    }

    // ---- Nano ID text: prefix + 21 characters ---------------------------------------------------------------------------

    /// <summary>Writes the prefix followed by the Nano ID.</summary>
    public static string FormatNanoId(string prefix, string value) => prefix + value;

    /// <summary>Reads the prefix followed by a valid Nano ID. The match is case-sensitive.</summary>
    public static bool TryParseNanoId(string? text, string prefix, out string value)
    {
        value = EmptyNanoId;
        if (text is null || text.Length != prefix.Length + NanoIdLength || !text.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var candidate = text.Substring(prefix.Length);
        if (!IsValidNanoId(candidate))
        {
            return false;
        }

        value = candidate;
        return true;
    }

    /// <summary>True when the value is exactly 21 characters from <c>A-Za-z0-9_-</c>.</summary>
    public static bool IsValidNanoId(string? value)
    {
        if (value is null || value.Length != NanoIdLength)
        {
            return false;
        }

        foreach (var c in value)
        {
            if (!NanoIdGenerator.IsValidCharacter(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Returns the value if it is a valid Nano ID, and throws otherwise. Used by generated constructors.</summary>
    public static string RequireNanoId(string value, string parameterName)
    {
        if (value is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        if (!IsValidNanoId(value))
        {
            throw new ArgumentException(
                "A Nano ID must be exactly " + NanoIdLength + " characters from A-Z, a-z, 0-9, '_' and '-'.",
                parameterName);
        }

        return value;
    }

    // ---- Ordering ----------------------------------------------------------------------------------------------------------

    /// <summary>Compares two IDs held in a <see cref="Guid"/> as unsigned big-endian bytes, which is creation order.</summary>
    public static int Compare(Guid x, Guid y) => GuidBytes.Compare(x, y);

    /// <summary>Compares two Nano IDs ordinally.</summary>
    public static int CompareNanoIds(string x, string y) => Math.Sign(string.CompareOrdinal(x, y));

    private static int HexValue(char c)
    {
        if (c >= '0' && c <= '9')
        {
            return c - '0';
        }

        if (c >= 'a' && c <= 'f')
        {
            return c - 'a' + 10;
        }

        if (c >= 'A' && c <= 'F')
        {
            return c - 'A' + 10;
        }

        return -1;
    }
}
