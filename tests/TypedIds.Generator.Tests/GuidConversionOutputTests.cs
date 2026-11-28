using Microsoft.CodeAnalysis.CSharp;

namespace TypedIds.Generator.Tests;

public class GuidConversionOutputTests
{
    [Theory]
    [InlineData("BackingTypes.UUIDv7")]
    [InlineData("BackingTypes.UUIDv4")]
    [InlineData("BackingTypes.ULID")]
    public void Guid_backed_ids_get_FromGuid_and_AsGuid(string backing)
    {
        var source = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("x_", {{backing}})] public readonly partial record struct XId;
            """).SingleSource();

        Assert.Contains("public static global::XId FromGuid(global::System.Guid id) => new global::XId(id);", source);
        Assert.Contains("public global::System.Guid AsGuid() => _value;", source);
    }

    [Fact]
    public void A_nano_id_gets_neither_because_it_has_no_guid()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId(BackingTypes.NanoID)] public readonly partial record struct XId;
            """).SingleSource();

        Assert.DoesNotContain("FromGuid", source);
        Assert.DoesNotContain("AsGuid", source);
    }

    [Fact]
    public void AsGuid_is_readonly_on_a_struct_that_is_not_and_plain_on_a_class()
    {
        var writable = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public partial struct W { }
            """).SingleSource();
        var immutable = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public readonly partial struct I { }
            """).SingleSource();
        var reference = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId] public sealed partial class C;
            """).SingleSource();

        Assert.Contains("public readonly global::System.Guid AsGuid()", writable);
        Assert.Contains("public global::System.Guid AsGuid()", immutable);
        Assert.DoesNotContain("readonly global::System.Guid AsGuid", immutable);
        Assert.Contains("public global::System.Guid AsGuid()", reference);
        Assert.DoesNotContain("readonly global::System.Guid AsGuid", reference);
        Assert.Contains("public static global::C FromGuid(global::System.Guid id) => new global::C(id);", reference);
    }

    [Fact]
    public void The_members_compile_for_every_kind_as_csharp_8_where_the_kind_allows()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("a_")] public readonly partial struct A { }
            [TypedId("b_", BackingTypes.ULID)] public partial struct B { }
            [TypedId("c_")] public sealed partial class C { }
            [TypedId("d_", BackingTypes.NanoID)] public sealed partial class D { }
            """, LanguageVersion.CSharp8);

        Assert.Empty(run.Problems);
        Assert.Equal(4, run.Sources.Length);
    }
}
