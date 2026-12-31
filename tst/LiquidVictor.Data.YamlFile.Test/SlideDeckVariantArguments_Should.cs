using LV;
using LiquidVictor.Enumerations;

namespace LiquidVictor.Data.YamlFile.Test;

public class SlideDeckVariantArguments_Should
{
    [Fact]
    [Trait("Category", "Unit")]
    public void ParseFormatAndRepeatedDefineArguments()
    {
        var (command, config) = new[] { "Build", "-Format:Keynote", "-Define:Appendix", "-Define:Exercises" }.Parse();

        Assert.Equal(Command.Build, command);
        Assert.Equal(Format.Keynote, config.Format);
        Assert.Equal(["Appendix", "Exercises"], config.Defines);
    }

    [Theory]
    [InlineData("-Format:NotAFormat")]
    [InlineData("-Format:99")]
    [Trait("Category", "Unit")]
    public void RejectUndefinedFormatArguments(string argument)
    {
        var exception = Assert.Throws<ArgumentException>(() => new[] { "Build", argument }.Parse());

        Assert.Contains("Invalid presentation format", exception.Message);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void ReportMalformedYamlExclusionFormat()
    {
        const string yaml = """
            Id: 1f3b0bf9-8f04-4e77-9c0a-86b0849c4000
            Includes:
              - Id: 2f3b0bf9-8f04-4e77-9c0a-86b0849c4000
                IncludeType: Slide
                ExcludeIf:
                  - Format: NotAFormat
            """;

        var exception = Assert.Throws<InvalidDataException>(() => LiquidVictor.Data.YamlFile.SlideDeck.Parse(yaml));

        Assert.Contains("ExcludeIf", exception.Message);
    }
}
