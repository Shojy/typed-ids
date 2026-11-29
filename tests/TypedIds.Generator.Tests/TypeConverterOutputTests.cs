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

    private static string SourceFor(GeneratorRun run, string name)
        => run.Sources.Single(source => source.HintName.StartsWith(name, StringComparison.Ordinal)).SourceText.ToString();
}
