using Microsoft.CodeAnalysis.CSharp;

namespace TypedIds.Generator.Tests;

public class ReferenceTypeOutputTests
{
    [Fact]
    public void Record_classes_compile_as_csharp_9()
    {
        // Record classes arrived in C# 9. IParsable<T> needs C# 11, so it is left out here.
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("a_", BackingTypes.UUIDv7)] public sealed partial record A { }
            [TypedId("b_", BackingTypes.UUIDv4)] public sealed partial record B { }
            [TypedId("c_", BackingTypes.ULID)] public sealed partial record C { }
            [TypedId("d_", BackingTypes.NanoID)] public sealed partial record D { }
            """, LanguageVersion.CSharp9);

        Assert.Empty(run.Problems);
        Assert.Equal(4, run.Sources.Length);
        Assert.All(run.Sources, source => Assert.DoesNotContain("IParsable", source.SourceText.ToString()));
    }

    [Theory]
    [InlineData("class", "partial class ")]
    [InlineData("record", "partial record ")]
    public void The_declaration_keyword_matches_the_kind(string keyword, string expected)
    {
        var source = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId] public sealed partial {{keyword}} Kind;
            """).SingleSource();

        Assert.Contains(expected + "Kind :", source);
        Assert.DoesNotContain("record struct", source);
    }

    [Fact]
    public void A_class_gets_an_empty_instance_that_registers_itself_as_the_witness()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            namespace Demo;
            [TypedId("cus_")] public sealed partial class CustomerId;
            """).SingleSource();

        Assert.Contains("public static readonly global::Demo.CustomerId Empty = global::TypedIds.Internal.TypedIdSupport.RegisterWitness(new global::Demo.CustomerId(global::System.Guid.Empty));", source);
        Assert.DoesNotContain("Empty => default", source);
    }

    [Fact]
    public void A_nano_id_class_starts_from_the_empty_nano_id()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId(BackingTypes.NanoID)] public sealed partial class TokenId;
            """).SingleSource();

        Assert.Contains("RegisterWitness(new global::TokenId(global::TypedIds.Internal.TypedIdSupport.EmptyNanoId))", source);
    }

    [Fact]
    public void A_plain_class_writes_null_safe_equality_and_a_record_class_leaves_it_to_the_compiler()
    {
        var plain = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed partial class Plain;
            """).SingleSource();
        var record = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed partial record Rec;
            """).SingleSource();

        Assert.Contains("operator ==(global::Plain? left, global::Plain? right)", plain);
        Assert.Contains("public override bool Equals(object? obj)", plain);
        Assert.Contains("public override int GetHashCode()", plain);
        Assert.DoesNotContain("operator ==", record);
        Assert.DoesNotContain("GetHashCode", record);
        Assert.DoesNotContain("Equals(", record);
    }

    [Fact]
    public void Class_members_are_never_marked_readonly_and_comparisons_accept_null()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed partial class Plain;
            """).SingleSource();

        Assert.DoesNotContain("readonly bool", source);
        Assert.DoesNotContain("readonly override", source);
        Assert.Contains("CompareTo(global::Plain? other) => other is null ? 1 :", source);
        Assert.Contains("operator <(global::Plain? left, global::Plain? right)", source);
        Assert.Contains("out global::Plain? id", source);
    }

    [Fact]
    public void A_struct_still_writes_no_nullable_annotations_on_itself()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct Id;
            """).SingleSource();

        Assert.DoesNotContain("global::Id?", source);
        Assert.Contains("static global::Id Empty => default;", source);
    }

    [Fact]
    public void A_JsonConverter_the_author_wrote_is_left_alone_so_it_is_not_applied_twice()
    {
        const string code = """
            using TypedIds;
            using TypedIds.Json;
            using System.Text.Json.Serialization;
            [TypedId][JsonConverter(typeof(TypedIdJsonConverter<Mine>))] public sealed partial class Mine;
            [TypedId] public sealed partial class Theirs;
            """;

        var run = GeneratorHarness.Run(code);

        Assert.Empty(run.Problems);
        var mine = run.Sources.Single(source => source.HintName.StartsWith("Mine", StringComparison.Ordinal)).SourceText.ToString();
        var theirs = run.Sources.Single(source => source.HintName.StartsWith("Theirs", StringComparison.Ordinal)).SourceText.ToString();
        Assert.DoesNotContain("JsonConverter", mine);
        Assert.Contains("JsonConverter", theirs);
    }

    [Fact]
    public void A_class_nested_in_other_types_is_wrapped_in_matching_declarations()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            namespace A.B
            {
                public partial record Outer
                {
                    public partial struct Middle
                    {
                        [TypedId] public sealed partial class Leaf;
                    }
                }
            }
            """);

        Assert.Empty(run.Problems);
        var source = run.SingleSource();
        Assert.Contains("partial record Outer", source);
        Assert.Contains("partial struct Middle", source);
        Assert.Contains("partial class Leaf :", source);
    }
}
