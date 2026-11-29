namespace TypedIds.Generator.Tests;

public class TypeConverterOutputTests
{
    [Theory]
    [InlineData("readonly partial record struct")]
    [InlineData("readonly partial struct")]
    [InlineData("partial struct")]
    [InlineData("sealed partial class")]
    [InlineData("sealed partial record")]
    public void Every_declaration_form_gets_the_type_converter_attribute(string declaration)
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            namespace Demo;
            [TypedId("usr_")]
            public {{declaration}} UserId;
            """);

        Assert.Empty(run.Problems);
        Assert.Contains(
            "[global::System.ComponentModel.TypeConverter(typeof(global::TypedIds.ComponentModel.TypedIdTypeConverter<global::Demo.UserId>))]",
            run.SingleSource());
    }

    [Fact]
    public void A_TypeConverter_the_author_wrote_is_left_alone_so_it_is_not_applied_twice()
    {
        const string code = """
            using System.ComponentModel;
            using TypedIds;
            using TypedIds.ComponentModel;
            public sealed class OwnConverter : TypeConverter;
            [TypedId][TypeConverter(typeof(OwnConverter))] public readonly partial record struct Mine;
            [TypedId][TypeConverter(typeof(TypedIdTypeConverter<Spelled>))] public sealed partial class Spelled;
            [TypedId] public readonly partial record struct Theirs;
            """;

        var run = GeneratorHarness.Run(code);

        // Two TypeConverter attributes on one type would be error CS0579.
        Assert.Empty(run.Problems);
        Assert.DoesNotContain("TypeConverter", SourceFor(run, "Mine"));
        Assert.DoesNotContain("TypeConverter", SourceFor(run, "Spelled"));
        Assert.Contains("TypeConverter", SourceFor(run, "Theirs"));
    }

    [Fact]
    public void A_TypeConverter_written_on_another_part_of_the_type_is_also_left_alone()
    {
        var run = GeneratorHarness.Run("""
            using System.ComponentModel;
            using TypedIds;
            using TypedIds.ComponentModel;
            [TypedId] public readonly partial record struct Split;
            [TypeConverter(typeof(TypedIdTypeConverter<Split>))] public readonly partial record struct Split;
            """);

        Assert.Empty(run.Problems);
        Assert.DoesNotContain("TypeConverter", run.SingleSource());
    }

    [Theory]
    [InlineData("[TypedId(\"usr_\", DisableTypeConverter = true)]")]
    [InlineData("[TypedId(\"usr_\", BackingTypes.ULID, DisableTypeConverter = true)]")]
    [InlineData("[TypedId(BackingTypes.NanoID, DisableTypeConverter = true)]")]
    [InlineData("[TypedId(DisableTypeConverter = true)]")]
    [InlineData("[TypedId(prefix: \"usr_\", DisableTypeConverter = true)]")]
    public void DisableTypeConverter_stops_the_attribute_being_written_whatever_the_other_arguments(string attribute)
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            {{attribute}}
            public readonly partial record struct UserId;
            """);

        Assert.Empty(run.Problems);
        Assert.DoesNotContain("TypeConverter", run.SingleSource());
    }

    [Theory]
    [InlineData("readonly partial record struct")]
    [InlineData("partial struct")]
    [InlineData("sealed partial class")]
    [InlineData("sealed partial record")]
    public void DisableTypeConverter_applies_to_every_declaration_form(string declaration)
    {
        var run = GeneratorHarness.Run($$"""
            using TypedIds;
            [TypedId("usr_", DisableTypeConverter = true)]
            public {{declaration}} UserId;
            """);

        Assert.Empty(run.Problems);
        Assert.DoesNotContain("TypeConverter", run.SingleSource());
    }

    [Fact]
    public void DisableTypeConverter_only_affects_the_id_it_is_set_on()
    {
        var run = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("a_", DisableTypeConverter = true)] public readonly partial record struct Off;
            [TypedId("b_", DisableTypeConverter = false)] public readonly partial record struct ExplicitlyOn;
            [TypedId("c_")] public readonly partial record struct On;
            """);

        Assert.Empty(run.Problems);
        Assert.DoesNotContain("TypeConverter", SourceFor(run, "Off"));
        Assert.Contains("TypeConverter", SourceFor(run, "ExplicitlyOn"));
        Assert.Contains("TypeConverter", SourceFor(run, "On"));
    }

    [Fact]
    public void DisableTypeConverter_still_leaves_the_json_converter_and_the_rest_of_the_output()
    {
        var source = GeneratorHarness.Run("""
            using TypedIds;
            [TypedId("usr_", DisableTypeConverter = true)] public readonly partial record struct UserId;
            """).SingleSource();

        Assert.Contains("JsonConverter(typeof(global::TypedIds.Json.TypedIdJsonConverter<global::UserId>))", source);
        Assert.Contains("public static global::UserId Parse(string s)", source);
    }

    [Fact]
    public void An_ID_that_disables_the_type_converter_may_still_write_its_own()
    {
        var run = GeneratorHarness.Run("""
            using System.ComponentModel;
            using TypedIds;
            public sealed class OwnConverter : TypeConverter;
            [TypedId(DisableTypeConverter = true)][TypeConverter(typeof(OwnConverter))] public readonly partial record struct Both;
            """);

        Assert.Empty(run.Problems);
        Assert.DoesNotContain("TypeConverter", run.SingleSource());
    }

    private static string SourceFor(GeneratorRun run, string name)
        => run.Sources.Single(source => source.HintName.StartsWith(name, StringComparison.Ordinal)).SourceText.ToString();
}
