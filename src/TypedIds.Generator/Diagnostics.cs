using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace TypedIds.Generator;

internal static class Descriptors
{
    private const string Category = "TypedIds";

    public static readonly DiagnosticDescriptor MustBePartial = new(
        "TID001",
        "Typed ID must be partial",
        "'{0}' has [TypedId] but is not declared partial. Add the 'partial' modifier.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ContainerMustBePartial = new(
        "TID002",
        "Containing type must be partial",
        "'{0}' is nested in '{1}', which is not declared partial. Add the 'partial' modifier to every containing type.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MustNotBeGeneric = new(
        "TID003",
        "Typed ID must not be generic",
        "'{0}' is generic, or nested in a generic type. Typed IDs cannot be generic.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MustNotHaveParameterList = new(
        "TID004",
        "Record struct must not declare a parameter list",
        "'{0}' declares a record parameter list. Remove it: the generator adds the value itself.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidPrefix = new(
        "TID005",
        "Invalid typed ID prefix",
        "The prefix '{0}' on '{1}' is not valid. Use up to 64 letters, digits, '_', '-', '.' or ':'.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnknownBackingType = new(
        "TID006",
        "Unknown backing type",
        "'{0}' on '{1}' is not a known BackingTypes value",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor LanguageVersionTooLow = new(
        "TID007",
        "C# 8.0 or later is required",
        "The code generated for '{0}' needs C# 8.0 or later. Set <LangVersion> to 8.0 or higher.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ClassMustBeSealed = new(
        "TID008",
        "Typed ID class must be sealed",
        "'{0}' must be a sealed class that is not static. Add the 'sealed' modifier: typed IDs cannot be inherited.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly Dictionary<string, DiagnosticDescriptor> ById = new()
    {
        [MustBePartial.Id] = MustBePartial,
        [ContainerMustBePartial.Id] = ContainerMustBePartial,
        [MustNotBeGeneric.Id] = MustNotBeGeneric,
        [MustNotHaveParameterList.Id] = MustNotHaveParameterList,
        [InvalidPrefix.Id] = InvalidPrefix,
        [UnknownBackingType.Id] = UnknownBackingType,
        [LanguageVersionTooLow.Id] = LanguageVersionTooLow,
        [ClassMustBeSealed.Id] = ClassMustBeSealed,
    };

    public static DiagnosticDescriptor Get(string id) => ById[id];
}

/// <summary>A source location that can be compared and cached. <see cref="Location"/> itself cannot.</summary>
internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    public static LocationInfo? From(Location location)
        => location.SourceTree is null
            ? null
            : new LocationInfo(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);

    public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);
}

/// <summary>A diagnostic held as plain data so the incremental pipeline can cache it.</summary>
internal sealed record DiagnosticInfo(string Id, LocationInfo? Location, EquatableArray<string> Arguments)
{
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location location, params string[] arguments)
        => new(descriptor.Id, LocationInfo.From(location), new EquatableArray<string>(System.Collections.Immutable.ImmutableArray.Create(arguments)));

    public Diagnostic ToDiagnostic()
    {
        var args = new object[Arguments.Items.Length];
        for (var i = 0; i < args.Length; i++)
        {
            args[i] = Arguments.Items[i];
        }

        return Diagnostic.Create(Descriptors.Get(Id), Location?.ToLocation(), args);
    }
}
