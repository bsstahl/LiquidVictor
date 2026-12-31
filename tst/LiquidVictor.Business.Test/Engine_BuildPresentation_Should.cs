using LiquidVictor.Business;
using LiquidVictor.Builders;
using LiquidVictor.Data.Hardcoded;
using LiquidVictor.Entities;
using LiquidVictor.Enumerations;
using LiquidVictor.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace LiquidVictor.Business.Test;

public class Engine_BuildPresentation_Should
{
    [Fact]
    [Trait("Category", "Unit")]
    public void ApplyBuildVariantBeforePassingDeckToPresentationBuilder()
    {
        var includedSlide = new SlideBuilder().Id(Guid.NewGuid()).Build();
        var excludedSlide = new SlideBuilder().Id(Guid.NewGuid()).Build();
        var deck = new SlideDeck(
            Guid.NewGuid(), "Build variant test", string.Empty, string.Empty, "black",
            new Uri("about:blank"), string.Empty, Transition.Slide, AspectRatio.Widescreen,
            Format.Session,
            new[]
            {
                new DeckInclude(excludedSlide.Id, IncludeType.Slide, [excludedSlide],
                    [new ExclusionCondition(format: Format.Keynote)]),
                new DeckInclude(includedSlide.Id, IncludeType.Slide, [includedSlide])
            }.OrderBy(_ => 0));
        var presentationBuilder = new CapturePresentationBuilder();
        var services = new ServiceCollection()
            .AddSingleton<ISlideDeckReadRepository>(new SlideDeckRepository([deck]))
            .AddSingleton<IPresentationBuilder>(presentationBuilder)
            .BuildServiceProvider();

        new Engine(services).BuildPresentation(deck.Id, string.Empty, Format.Keynote, []);

        Assert.NotNull(presentationBuilder.SlideDeck);
        Assert.Equal(Format.Keynote, presentationBuilder.SlideDeck.Format);
        Assert.Equal(includedSlide.Id, Assert.Single(presentationBuilder.SlideDeck.Slides).Value.Id);
        Assert.Equal(Format.Session, deck.Format);
        Assert.Equal(2, deck.Slides.Count);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void ApplySlideDeckUrlOverrideWithoutMutatingSourceDeck()
    {
        var originalUrl = new Uri("https://example.com/original");
        var overrideUrl = new Uri("https://example.com/keynote");
        var slide = new SlideBuilder().Id(Guid.NewGuid()).Build();
        var deck = new SlideDeck(
            Guid.NewGuid(), "Build URL test", string.Empty, string.Empty, "black",
            originalUrl, string.Empty, Transition.Slide, AspectRatio.Widescreen,
            Format.Session,
            new[] { new DeckInclude(slide.Id, IncludeType.Slide, [slide]) }.OrderBy(_ => 0));
        var presentationBuilder = new CapturePresentationBuilder();
        var services = new ServiceCollection()
            .AddSingleton<ISlideDeckReadRepository>(new SlideDeckRepository([deck]))
            .AddSingleton<IPresentationBuilder>(presentationBuilder)
            .BuildServiceProvider();

        new Engine(services).BuildPresentation(deck.Id, string.Empty, null, [], overrideUrl);

        Assert.Equal(overrideUrl, presentationBuilder.SlideDeck?.SlideDeckUrl);
        Assert.Equal(originalUrl, deck.SlideDeckUrl);
    }

    private sealed class CapturePresentationBuilder : IPresentationBuilder
    {
        public SlideDeck? SlideDeck { get; private set; }

        public void CreatePresentation(string filepath, SlideDeck slideDeck)
        {
            this.SlideDeck = slideDeck;
        }

        public void CompilePresentation(SlideDeck slideDeck)
        {
            this.SlideDeck = slideDeck;
        }
    }
}
