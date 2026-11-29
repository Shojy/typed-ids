using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace TypedIds.Generator;

/// <summary>
/// Writes the other half of every <c>partial struct</c> or <c>partial record struct</c> marked with
/// <c>[TypedId]</c>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class TypedIdGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "TypedIds.TypedIdAttribute";
    private const int MaxPrefixLength = 64;
    private const string DisableTypeConverterName = "DisableTypeConverter";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var results = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeMetadataName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (ctx, cancellationToken) => Parse(ctx, cancellationToken))
            .Where(static result => result is not null);

        context.RegisterSourceOutput(results, static (production, result) => Execute(production, result!));
    }

    private static void Execute(SourceProductionContext context, ParseResult result)
    {
        foreach (var diagnostic in result.Diagnostics)
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic());
        }

        if (result.Model is { } model)
        {
            context.AddSource(HintName(model), SourceText.From(Emitter.Emit(model), Encoding.UTF8));
        }
    }

    private static ParseResult? Parse(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.TargetSymbol is not INamedTypeSymbol symbol || context.TargetNode is not TypeDeclarationSyntax syntax)
        {
            return null;
        }

        // Interfaces and enums are not valid targets. The attribute's AttributeUsage already reports that.
        if (symbol.TypeKind != TypeKind.Struct && symbol.TypeKind != TypeKind.Class)
        {
            return null;
        }

        var isClass = symbol.TypeKind == TypeKind.Class;

        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var location = syntax.Identifier.GetLocation();
        var name = symbol.Name;

        if (!IsPartial(syntax))
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.MustBePartial, location, name));
        }

        if (syntax.TypeParameterList is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.MustNotBeGeneric, location, name));
        }

        // The generated members are not virtual, so a class that could be inherited from would be a trap.
        if (isClass && (!symbol.IsSealed || symbol.IsStatic))
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.ClassMustBeSealed, location, name));
        }

        if (syntax is RecordDeclarationSyntax { ParameterList: not null })
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.MustNotHaveParameterList, location, name));
        }

        var containers = ImmutableArray.CreateBuilder<ContainerInfo>();
        for (var parent = syntax.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is not TypeDeclarationSyntax container)
            {
                continue;
            }

            if (!IsPartial(container))
            {
                diagnostics.Add(DiagnosticInfo.Create(Descriptors.ContainerMustBePartial, location, name, container.Identifier.Text));
            }

            if (container.TypeParameterList is not null)
            {
                diagnostics.Add(DiagnosticInfo.Create(Descriptors.MustNotBeGeneric, location, name));
            }

            containers.Insert(0, new ContainerInfo(KeywordOf(container), container.Identifier.Text));
        }

        ReadAttribute(context.Attributes[0], out var prefix, out var backingValue, out var disableTypeConverter);

        if (!IsValidPrefix(prefix))
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.InvalidPrefix, location, prefix, name));
        }

        if (backingValue < (int)Backing.UuidV7 || backingValue > (int)Backing.NanoId)
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.UnknownBackingType, location, backingValue.ToString(CultureInfo.InvariantCulture), name));
        }

        var compilation = context.SemanticModel.Compilation;
        var languageVersion = (compilation as CSharpCompilation)?.LanguageVersion ?? LanguageVersion.Latest;
        if (languageVersion < LanguageVersion.CSharp8)
        {
            diagnostics.Add(DiagnosticInfo.Create(Descriptors.LanguageVersionTooLow, location, name));
        }

        var diagnosticArray = new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable());
        if (diagnostics.Count > 0)
        {
            return new ParseResult(null, diagnosticArray);
        }

        var model = new TypedIdModel(
            Namespace: symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString(),
            Containers: new EquatableArray<ContainerInfo>(containers.ToImmutable()),
            Name: syntax.Identifier.Text,
            FullyQualifiedName: symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            Kind: KindOf(syntax),
            IsReadOnly: symbol.IsReadOnly,
            Prefix: prefix,
            Backing: (Backing)backingValue,
            // Implementing IParsable<T> needs static abstract members, which arrived in C# 11 and .NET 7.
            EmitParsable: languageVersion >= LanguageVersion.CSharp11
                && IsAvailable(compilation, "System.IParsable`1")
                && IsAvailable(compilation, "System.Diagnostics.CodeAnalysis.NotNullWhenAttribute")
                && IsAvailable(compilation, "System.Diagnostics.CodeAnalysis.MaybeNullWhenAttribute"),
            // If the ID already carries [JsonConverter], the author wants it that way: the System.Text.Json source
            // generator only sees attributes written in the author's own source, never ours. It cannot be applied twice.
            EmitJsonConverter: IsAvailable(compilation, "System.Text.Json.Serialization.JsonConverterAttribute")
                && IsAvailable(compilation, "TypedIds.Json.TypedIdJsonConverter`1")
                && !symbol.GetAttributes().Any(attribute
                    => attribute.AttributeClass?.ToDisplayString() == "System.Text.Json.Serialization.JsonConverterAttribute"),
            // Likewise for [TypeConverter]: it cannot be applied twice, and an author who wrote one chose it. This also
            // keeps an ID that already names its own converter compiling when the package is upgraded.
            EmitTypeConverter: !disableTypeConverter
                && IsAvailable(compilation, "System.ComponentModel.TypeConverterAttribute")
                && IsAvailable(compilation, "TypedIds.ComponentModel.TypedIdTypeConverter`1")
                && !symbol.GetAttributes().Any(attribute
                    => attribute.AttributeClass?.ToDisplayString() == "System.ComponentModel.TypeConverterAttribute"),
            EmitNotNullWhen: IsAvailable(compilation, "System.Diagnostics.CodeAnalysis.NotNullWhenAttribute"));

        return new ParseResult(model, diagnosticArray);
    }

    /// <summary>
    /// Reads the constructor arguments by parameter type, so both <c>[TypedId("p", backing)]</c> and
    /// <c>[TypedId(backing)]</c> work, and omitted optional arguments fall back to their declared defaults.
    /// Also reads the named <c>DisableTypeConverter</c> property, which is off unless it is set.
    /// </summary>
    private static void ReadAttribute(AttributeData attribute, out string prefix, out int backing, out bool disableTypeConverter)
    {
        prefix = string.Empty;
        backing = (int)Backing.UuidV7;
        disableTypeConverter = false;

        foreach (var named in attribute.NamedArguments)
        {
            if (named.Key == DisableTypeConverterName && named.Value.Value is bool disabled)
            {
                disableTypeConverter = disabled;
            }
        }

        var constructor = attribute.AttributeConstructor;
        if (constructor is null)
        {
            return;
        }

        var arguments = attribute.ConstructorArguments;
        for (var i = 0; i < constructor.Parameters.Length; i++)
        {
            var parameter = constructor.Parameters[i];
            object? value = i < arguments.Length
                ? arguments[i].Value
                : parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null;

            if (parameter.Type.SpecialType == SpecialType.System_String)
            {
                prefix = value as string ?? string.Empty;
            }
            else if (value is int number)
            {
                backing = number;
            }
        }
    }

    private static bool IsValidPrefix(string prefix)
    {
        if (prefix.Length > MaxPrefixLength)
        {
            return false;
        }

        return prefix.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
            || c == '_' || c == '-' || c == '.' || c == ':');
    }

    private static TypedIdKind KindOf(TypeDeclarationSyntax syntax)
        => syntax.Kind() switch
        {
            SyntaxKind.RecordStructDeclaration => TypedIdKind.RecordStruct,
            SyntaxKind.RecordDeclaration => TypedIdKind.RecordClass,
            SyntaxKind.ClassDeclaration => TypedIdKind.Class,
            _ => TypedIdKind.Struct,
        };

    private static bool IsPartial(TypeDeclarationSyntax syntax)
        => syntax.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword));

    private static string KeywordOf(TypeDeclarationSyntax syntax)
        => syntax.Kind() switch
        {
            SyntaxKind.StructDeclaration => "struct",
            SyntaxKind.InterfaceDeclaration => "interface",
            SyntaxKind.RecordDeclaration => "record",
            SyntaxKind.RecordStructDeclaration => "record struct",
            _ => "class",
        };

    /// <summary>
    /// True when the type exists and the consumer can use it. A type can be found but be internal to
    /// another assembly, such as a polyfill, and emitting code that uses it would not compile.
    /// </summary>
    private static bool IsAvailable(Compilation compilation, string metadataName)
    {
        var type = compilation.GetTypeByMetadataName(metadataName);
        return type is not null && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);
    }

    private static string HintName(TypedIdModel model)
    {
        var builder = new StringBuilder();
        foreach (var c in model.FullyQualifiedName.Replace("global::", string.Empty))
        {
            builder.Append(char.IsLetterOrDigit(c) || c == '.' ? c : '_');
        }

        return builder.Append(".g.cs").ToString();
    }
}
