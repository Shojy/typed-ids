using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
#if NET11_0_OR_GREATER
using Basic.Reference.Assemblies;
#else
using Basic.Reference.Assemblies;
#endif

namespace TypedIds.Generator.Tests;

/// <summary>Runs the generator over a snippet and reports what it produced and whether the result compiles.</summary>
internal static class GeneratorHarness
{
    public static GeneratorRun Run(string source, LanguageVersion languageVersion = LanguageVersion.Latest)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(languageVersion);
        var compilation = CreateCompilation(CSharpSyntaxTree.ParseText(source, parseOptions));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { new TypedIdGenerator().AsSourceGenerator() },
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        var generated = driver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).ToImmutableArray();
        return new GeneratorRun(output, generatorDiagnostics, generated);
    }

    public static CSharpCompilation CreateCompilation(SyntaxTree tree)
    {
        var references = new List<MetadataReference>(
#if NET11_0_OR_GREATER
            Net110.References.All);
#else
            Net100.References.All);
#endif
        references.Add(MetadataReference.CreateFromFile(typeof(TypedIdAttribute).Assembly.Location));

        return CSharpCompilation.Create(
            "GeneratorTests",
            new[] { tree },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }
}

internal sealed record GeneratorRun(
    Compilation Output,
    ImmutableArray<Diagnostic> GeneratorDiagnostics,
    ImmutableArray<GeneratedSourceResult> Sources)
{
    /// <summary>Every warning and error in the compilation after generation, including generator diagnostics.</summary>
    public IReadOnlyList<Diagnostic> Problems
        => Output.GetDiagnostics()
            .Concat(GeneratorDiagnostics)
            .Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .ToList();

    public IReadOnlyList<string> ProblemIds => Problems.Select(d => d.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();

    public string SingleSource() => Sources.Single().SourceText.ToString();
}
