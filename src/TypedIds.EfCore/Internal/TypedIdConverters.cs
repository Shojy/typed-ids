using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TypedIds.EfCore.Internal;

/// <summary>Builds the converter for a typed ID when only its type is known at run time.</summary>
internal static class TypedIdConverters
{
    public static ValueConverter Create(TypedIdMetadata metadata, TypedIdStorage storage)
    {
        var converterType = storage == TypedIdStorage.Value
            ? typeof(TypedIdValueConverter<,>).MakeGenericType(metadata.IdType, metadata.ValueType)
            : typeof(TypedIdStringConverter<>).MakeGenericType(metadata.IdType);

        return (ValueConverter)Activator.CreateInstance(converterType)!;
    }

    public static Type ProviderType(TypedIdMetadata metadata, TypedIdStorage storage)
        => storage == TypedIdStorage.Value ? metadata.ValueType : typeof(string);

    public static ConverterMappingHints? Hints(TypedIdMetadata metadata, TypedIdStorage storage)
    {
        if (storage == TypedIdStorage.PrefixedString)
        {
            return new ConverterMappingHints(size: metadata.TextLength, unicode: false);
        }

        return metadata.ValueType == typeof(string)
            ? new ConverterMappingHints(size: metadata.ValueTextLength, unicode: false)
            : null;
    }
}
