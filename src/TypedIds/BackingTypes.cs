namespace TypedIds;

/// <summary>
/// The kind of identifier a typed ID wraps. This controls how new IDs are generated and how they read as text.
/// </summary>
public enum BackingTypes
{
    /// <summary>
    /// A time-ordered UUID (RFC 9562 version 7), stored as a <see cref="System.Guid"/>.
    /// Written as 32 lowercase hex digits without hyphens. This is the default.
    /// </summary>
    UUIDv7 = 0,

    /// <summary>
    /// A random UUID (RFC 9562 version 4), stored as a <see cref="System.Guid"/>.
    /// Written as 32 lowercase hex digits without hyphens.
    /// </summary>
    UUIDv4 = 1,

    /// <summary>
    /// A ULID: a 48-bit millisecond timestamp and 80 random bits, stored as a <see cref="System.Guid"/>.
    /// Written as 26 lowercase Crockford base 32 characters.
    /// </summary>
    ULID = 2,

    /// <summary>
    /// A Nano ID: 21 random characters from the URL-safe alphabet <c>A-Za-z0-9_-</c>, stored as a <see cref="string"/>.
    /// </summary>
    NanoID = 3,
}
