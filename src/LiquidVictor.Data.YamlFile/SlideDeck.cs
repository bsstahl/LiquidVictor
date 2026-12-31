using LiquidVictor.Enumerations;
using YamlDotNet.Serialization;

namespace LiquidVictor.Data.YamlFile;

internal class SlideDeck
{
    const Transition _defaultTransition = Enumerations.Transition.Slide;
    const Transition _defaultBackgroundTransition = Enumerations.Transition.Fade;
    const Format _defaultFormat = Enumerations.Format.Session;
    const FooterDisplay _defaultFooterDisplay = Enumerations.FooterDisplay.Default;

    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string SubTitle { get; set; } = string.Empty;
    public string Presenter { get; set; } = string.Empty;
    public string ThemeName { get; set; } = string.Empty;
    public string AspectRatio { get; set; } = string.Empty;
    public string PrintLinkText { get; set; } = string.Empty;
    public string Transition { get; set; } = string.Empty;
    public string BackgroundTransition { get; set; } = string.Empty;
    public string BackgroundContent { get; set; } = string.Empty;
    public string SlideDeckUrl { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string FooterDisplay { get; set; } = string.Empty;

    [Obsolete]
    public ChildId[] SlideIds { get; set; } = [];
    public Include[] Includes { get; set; } = [];
    public Resource[] Resources { get; set; } = [];


    internal Transition GetTransition() => Enum.TryParse<Enumerations.Transition>(this.Transition, out var result) 
        ? result  : _defaultTransition;

    // Backward compatibility: older slide decks don't specify BackgroundTransition,
    // so we keep the historical template default (Fade).
    internal Transition GetBackgroundTransition() => Enum.TryParse<Enumerations.Transition>(this.BackgroundTransition, out var result)
        ? result : _defaultBackgroundTransition;

    internal Format GetFormat()
    {
        if (string.IsNullOrWhiteSpace(this.Format))
            return _defaultFormat;
        if (!this.Format.Contains(',')
            && Enum.TryParse<Enumerations.Format>(this.Format, true, out var result)
            && Enum.IsDefined(result))
            return result;
        throw new InvalidDataException($"Invalid presentation format '{this.Format}' in SlideDeck {this.Id}.");
    }

    // If FooterDisplay is not specified (or not recognized), use the Default behavior
    internal FooterDisplay GetFooterDisplay() => Enum.TryParse<Enumerations.FooterDisplay>(this.FooterDisplay, true, out var result)
        && Enum.IsDefined(result) ? result : _defaultFooterDisplay;

    public static SlideDeck Parse(string yaml)
    {
        var deserializer = new DeserializerBuilder()
            .WithTypeConverter(new ChildIdYamlConverter())
            .Build();
        try
        {
            return deserializer.Deserialize<SlideDeck>(yaml);
        }
        catch (YamlDotNet.Core.YamlException ex)
        {
            throw new InvalidDataException("Unable to parse SlideDeck YAML. Check the IncludeType and ExcludeIf values.", ex);
        }
    }

    public override string ToString()
    {
        var serializer = new SerializerBuilder()
            .WithTypeConverter(new ChildIdYamlConverter())
            .Build();
        return serializer.Serialize(this);
    }
}
