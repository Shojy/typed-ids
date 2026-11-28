namespace TypedIds.EfCore;

/// <summary>What a typed ID column holds.</summary>
public enum TypedIdStorage
{
    /// <summary>
    /// The raw value without the prefix: a <see cref="System.Guid"/> for UUID and ULID backing, a string for Nano ID.
    /// A <c>uuid</c> or <c>uniqueidentifier</c> column is compact and fast to index. This is the default.
    /// </summary>
    Value = 0,

    /// <summary>
    /// The full text with the prefix, such as <c>usr_c171ad2dbe954ebba0f8ac3eabf88a51</c>. Wider, but the column says
    /// what kind of ID it holds, and a join between the wrong tables stands out.
    /// </summary>
    PrefixedString = 1,
}
