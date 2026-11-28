using Microsoft.CodeAnalysis.CSharp;

namespace TypedIds.Generator.Tests;

public class DiagnosticTests
{
    [Fact]
    public void TID001_a_type_that_is_not_partial()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("usr_")] public readonly struct UserId;
            """);

        Assert.Contains("TID001", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void TID001_names_the_type_and_points_at_it()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("usr_")] public readonly struct UserId;
            """);

        var diagnostic = Assert.Single(run.GeneratorDiagnostics, d => d.Id == "TID001");
        Assert.Contains("UserId", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(1, diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public void TID002_a_containing_type_that_is_not_partial()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            public class Outer
            {
                [TypedId] public readonly partial record struct UserId;
            }
            """);

        var diagnostic = Assert.Single(run.GeneratorDiagnostics, d => d.Id == "TID002");
        Assert.Contains("Outer", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Empty(run.Sources);
    }

    [Theory]
    [InlineData("[TypedId] public readonly partial record struct UserId<T>;")]
    [InlineData("public partial class Outer<T> { [TypedId] public readonly partial record struct UserId; }")]
    public void TID003_a_generic_type_or_container(string declaration)
    {
        var run = GeneratorHarness.Run("using TypedIds;\n" + declaration);

        Assert.Contains("TID003", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void TID004_a_record_struct_with_a_parameter_list()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct UserId(System.Guid Value);
            """);

        Assert.Contains("TID004", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("tab\\t")]
    [InlineData("quote\\\"")]
    [InlineData("slash/")]
    [InlineData("naïve_")]
    public void TID005_a_prefix_with_characters_that_are_not_allowed(string prefix)
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("{{prefix}}")] public readonly partial record struct UserId;
            """);

        Assert.Contains("TID005", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void TID005_a_prefix_that_is_too_long()
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("{{new string('p', 65)}}")] public readonly partial record struct UserId;
            """);

        Assert.Contains("TID005", run.GeneratorDiagnostics.Select(d => d.Id));
    }

    [Theory]
    [InlineData("usr_")]
    [InlineData("user-")]
    [InlineData("a.b:c_")]
    [InlineData("")]
    public void Valid_prefixes_are_accepted(string prefix)
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("{{prefix}}")] public readonly partial record struct UserId;
            """);

        Assert.Empty(run.GeneratorDiagnostics);
        Assert.Single(run.Sources);
    }

    [Fact]
    public void A_prefix_of_exactly_64_characters_is_accepted()
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("{{new string('p', 64)}}")] public readonly partial record struct UserId;
            """);

        Assert.Empty(run.GeneratorDiagnostics);
    }

    [Fact]
    public void TID006_a_backing_type_that_does_not_exist()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("usr_", (BackingTypes)99)] public readonly partial record struct UserId;
            """);

        Assert.Contains("TID006", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void TID007_a_language_version_older_than_csharp_8()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial struct UserId;
            """, LanguageVersion.CSharp7_3);

        Assert.Contains("TID007", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void Several_problems_on_one_type_are_all_reported()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("bad prefix")] public readonly struct UserId<T>;
            """);

        var ids = run.GeneratorDiagnostics.Select(d => d.Id).ToList();
        Assert.Contains("TID001", ids);
        Assert.Contains("TID003", ids);
        Assert.Contains("TID005", ids);
    }

    [Fact]
    public void An_interface_is_left_to_the_compiler_to_reject()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public partial interface NotAnId;
            """);

        Assert.Empty(run.GeneratorDiagnostics);
        Assert.Empty(run.Sources);
        Assert.Contains("CS0592", run.ProblemIds); // the attribute is only valid on structs and classes
    }

    [Theory]
    [InlineData("public partial class Open;")]
    [InlineData("public partial record Open;")]
    [InlineData("public abstract partial class Open;")]
    [InlineData("public static partial class Open;")]
    public void TID008_a_class_that_is_not_sealed(string declaration)
    {
        var run = GeneratorHarness.Run("using TypedIds;\n[TypedId] " + declaration);

        var diagnostic = Assert.Single(run.GeneratorDiagnostics, d => d.Id == "TID008");
        Assert.Contains("Open", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void A_sealed_class_needs_no_diagnostic()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed partial class Closed;
            """);

        Assert.Empty(run.GeneratorDiagnostics);
        Assert.Single(run.Sources);
    }

    [Fact]
    public void TID004_also_applies_to_a_record_class_with_a_parameter_list()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed partial record UserId(System.Guid Value);
            """);

        Assert.Contains("TID004", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void A_class_that_is_not_partial_gets_TID001_like_a_struct()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed class Closed;
            """);

        Assert.Contains("TID001", run.GeneratorDiagnostics.Select(d => d.Id));
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void Diagnostics_are_errors_so_a_broken_type_fails_the_build()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly struct UserId;
            """);

        Assert.All(run.GeneratorDiagnostics, d => Assert.Equal(Microsoft.CodeAnalysis.DiagnosticSeverity.Error, d.Severity));
    }
}
