using Microsoft.CodeAnalysis.CSharp;

namespace TypedIds.Generator.Tests;

public class GeneratedOutputTests
{
    [Theory]
    [InlineData("readonly partial record struct", "BackingTypes.UUIDv7")]
    [InlineData("readonly partial record struct", "BackingTypes.UUIDv4")]
    [InlineData("readonly partial record struct", "BackingTypes.ULID")]
    [InlineData("readonly partial record struct", "BackingTypes.NanoID")]
    [InlineData("readonly partial struct", "BackingTypes.UUIDv7")]
    [InlineData("readonly partial struct", "BackingTypes.NanoID")]
    [InlineData("partial struct", "BackingTypes.ULID")]
    [InlineData("partial record struct", "BackingTypes.UUIDv4")]
    [InlineData("sealed partial class", "BackingTypes.UUIDv7")]
    [InlineData("sealed partial class", "BackingTypes.UUIDv4")]
    [InlineData("sealed partial class", "BackingTypes.ULID")]
    [InlineData("sealed partial class", "BackingTypes.NanoID")]
    [InlineData("sealed partial record", "BackingTypes.UUIDv7")]
    [InlineData("sealed partial record", "BackingTypes.UUIDv4")]
    [InlineData("sealed partial record", "BackingTypes.ULID")]
    [InlineData("sealed partial record", "BackingTypes.NanoID")]
    public void Every_combination_compiles_without_warnings(string declaration, string backing)
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            namespace Demo;
            [TypedId("usr_", {{backing}})]
            public {{declaration}} UserId;
            """);

        Assert.Empty(run.Problems);
        Assert.Single(run.Sources);
    }

    [Fact]
    public void Both_attribute_arguments_are_optional()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct A;
            [TypedId("b_")] public readonly partial record struct B;
            [TypedId(BackingTypes.NanoID)] public readonly partial record struct C;
            [TypedId(backingType: BackingTypes.ULID)] public readonly partial record struct D;
            [TypedId("e_", backingType: BackingTypes.UUIDv4)] public readonly partial record struct E;
            """);

        Assert.Empty(run.Problems);
        Assert.Equal(5, run.Sources.Length);
    }

    [Fact]
    public void The_default_backing_is_uuid_v7_and_the_default_prefix_is_empty()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct PlainId;
            """).SingleSource();

        Assert.Contains("public const string Prefix = \"\";", source);
        Assert.Contains("NewUuidV7()", source);
    }

    [Theory]
    [InlineData("BackingTypes.UUIDv7", "NewUuidV7", "FormatUuid")]
    [InlineData("BackingTypes.UUIDv4", "NewUuidV4", "FormatUuid")]
    [InlineData("BackingTypes.ULID", "NewUlid", "FormatUlid")]
    [InlineData("BackingTypes.NanoID", "NewNanoId", "FormatNanoId")]
    public void Each_backing_uses_its_own_generator_and_format(string backing, string create, string format)
    {
        var source = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("x_", {{backing}})] public readonly partial record struct XId;
            """).SingleSource();

        Assert.Contains(create + "()", source);
        Assert.Contains(format + "(", source);
        Assert.Contains("public const string Prefix = \"x_\";", source);
    }

    [Fact]
    public void Record_structs_leave_equality_operators_to_the_compiler_and_plain_structs_write_their_own()
    {
        var record = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct R;
            """).SingleSource();
        var plain = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial struct S;
            """).SingleSource();

        Assert.DoesNotContain("operator ==", record);
        Assert.Contains("operator ==", plain);
        Assert.Contains("partial record struct R", record);
        Assert.Contains("partial struct S", plain);
    }

    [Fact]
    public void Members_of_a_struct_that_is_not_readonly_are_marked_readonly()
    {
        var writable = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public partial struct W;
            """).SingleSource();
        var immutable = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial struct I;
            """).SingleSource();

        Assert.Contains("public readonly bool IsEmpty", writable);
        Assert.Contains("public bool IsEmpty", immutable);
        Assert.DoesNotContain("public readonly bool IsEmpty", immutable);
    }

    [Fact]
    public void Nested_and_global_namespace_types_are_wrapped_correctly()
    {
        var nested = GeneratorHarness.Run("""
            using TypedIds;
            namespace A.B
            {
                public partial class Outer
                {
                    public partial struct Middle
                    {
                        [TypedId] public readonly partial record struct Leaf;
                    }
                }
            }
            """);
        var global = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct Root;
            """);

        Assert.Empty(nested.Problems);
        var source = nested.SingleSource();
        Assert.Contains("namespace A.B", source);
        Assert.Contains("partial class Outer", source);
        Assert.Contains("partial struct Middle", source);
        Assert.Equal("A.B.Outer.Middle.Leaf.g.cs", nested.Sources.Single().HintName);

        Assert.Empty(global.Problems);
        Assert.DoesNotContain("namespace", global.SingleSource());
    }

    [Fact]
    public void Two_types_with_the_same_name_in_different_namespaces_do_not_clash()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            namespace One { [TypedId] public readonly partial record struct Id; }
            namespace Two { [TypedId] public readonly partial record struct Id; }
            """);

        Assert.Empty(run.Problems);
        Assert.Equal(2, run.Sources.Select(s => s.HintName).Distinct().Count());
    }

    [Fact]
    public void Generated_files_are_marked_auto_generated_and_nullable_aware()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial record struct Marked;
            """).SingleSource();

        Assert.StartsWith("// <auto-generated/>", source);
        Assert.Contains("#nullable enable", source);
    }

    [Fact]
    public void Optional_interfaces_follow_what_the_consumer_can_use()
    {
        const string code = """
            using TypedIds;
            [TypedId] public readonly partial record struct Maybe;
            """;

        var modern = GeneratorHarness.Run(code, LanguageVersion.Latest).SingleSource();
        var older = GeneratorHarness.Run(code, LanguageVersion.CSharp10).SingleSource();

        Assert.Contains("global::System.IParsable<global::Maybe>", modern);
        Assert.DoesNotContain("IParsable", older);
        Assert.Contains("JsonConverter(typeof(global::TypedIds.Json.TypedIdJsonConverter<global::Maybe>))", older);
    }

    [Fact]
    public void Output_does_not_use_syntax_newer_than_csharp_8()
    {
        // Every backing and structs and sealed classes, compiled as C# 8. A newer construct anywhere would fail here.
        // Bodies are written { } because a semicolon-bodied struct declaration is itself a C# 12 feature.
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("a_", BackingTypes.UUIDv7)] public readonly partial struct A { }
            [TypedId("b_", BackingTypes.UUIDv4)] public partial struct B { }
            [TypedId("c_", BackingTypes.ULID)] public readonly partial struct C { }
            [TypedId("d_", BackingTypes.NanoID)] public partial struct D { }
            [TypedId("e_", BackingTypes.UUIDv7)] public sealed partial class E { }
            [TypedId("f_", BackingTypes.ULID)] public sealed partial class F { }
            [TypedId("g_", BackingTypes.NanoID)] public sealed partial class G { }
            """, LanguageVersion.CSharp8);

        Assert.Empty(run.Problems);
        Assert.Equal(7, run.Sources.Length);
    }

    [Fact]
    public void Output_is_identical_between_runs()
    {
        const string code = """
            using TypedIds;
            namespace Demo;
            [TypedId("usr_", BackingTypes.ULID)] public readonly partial record struct UserId;
            """;

        Assert.Equal(GeneratorHarness.Run(code).SingleSource(), GeneratorHarness.Run(code).SingleSource());
    }
}
