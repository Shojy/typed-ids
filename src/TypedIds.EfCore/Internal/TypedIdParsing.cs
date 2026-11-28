using System;

namespace TypedIds.EfCore.Internal;

/// <summary>Parses stored text. Lives outside the generic converter, and is called from its expression tree.</summary>
internal static class TypedIdParsing
{
    public static TId Parse<TId>(string text)
        where TId : struct, ITypedId<TId>
    {
        // default(TId) is only a witness for the generated parser. See ITypedId<TSelf>.
        if (default(TId).TryParseId(text, out var id))
        {
            return id;
        }

        throw new FormatException($"'{text}' is not a valid {typeof(TId).Name}.");
    }
}
