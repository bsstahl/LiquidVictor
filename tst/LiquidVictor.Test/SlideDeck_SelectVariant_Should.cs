using LiquidVictor.Builders;
using LiquidVictor.Entities;
using LiquidVictor.Enumerations;

namespace LiquidVictor.Test;

public class SlideDeck_SelectVariant_Should
{
    [Fact]
    [Trait("Category", "Unit")]
    public void ExcludeMatchingOccurrencesByFormatOrFlagWithoutRemovingRepeatedIds()
    {
        var repeatedSlide = new Slide { Id = Guid.NewGuid() };
        var blockId = Guid.NewGuid();
        var blockSlides = new[]
        {
            new Slide { Id = Guid.NewGuid() },
            new Slide { Id = Guid.NewGuid() }
        };
        var includes = new[]
        {
            new DeckInclude(repeatedSlide.Id, IncludeType.Slide, [repeatedSlide],
                [new ExclusionCondition(format: Format.Keynote)]),
            new DeckInclude(repeatedSlide.Id, IncludeType.Slide, [repeatedSlide]),
            new DeckInclude(blockId, IncludeType.Block, blockSlides,
                [new ExclusionCondition(format: Format.ShortSession), new ExclusionCondition(flag: "OmitBlock")]),
            new DeckInclude(blockId, IncludeType.Block, blockSlides,
                [new ExclusionCondition(format: Format.Workshop)])
        }.OrderBy(_ => 0);
        var deck = new SlideDeck(
            Guid.NewGuid(), "Variant deck", string.Empty, string.Empty, "black",
            new Uri("about:blank"), string.Empty, Transition.Slide, AspectRatio.Widescreen,
            Format.Session, includes);

        var keynote = deck.SelectVariant(Format.Keynote);
        Assert.Equal(3, keynote.IncludeEntries.Count);
        Assert.Equal(5, keynote.Slides.Count);
        var keynoteSlides = keynote.Slides.OrderBy(slide => slide.Key).Select(slide => slide.Value.Id);
        Assert.Equal(repeatedSlide.Id, keynoteSlides.First());
        Assert.Equal(blockSlides.Select(slide => slide.Id).Concat(blockSlides.Select(slide => slide.Id)), keynoteSlides.Skip(1));

        var flagged = deck.SelectVariant(flags: ["OmitBlock"]);
        Assert.Equal(4, flagged.Slides.Count);
        Assert.Equal(2, flagged.Slides.Count(slide => slide.Value.Id == repeatedSlide.Id));
        Assert.Equal(2, flagged.Slides.Count(slide => blockSlides.Any(blockSlide => blockSlide.Id == slide.Value.Id)));

        var shortSession = deck.SelectVariant(Format.ShortSession);
        Assert.Equal(4, shortSession.Slides.Count);
        Assert.Equal(2, shortSession.Slides.Count(slide => slide.Value.Id == repeatedSlide.Id));
        Assert.Equal(2, shortSession.Slides.Count(slide => blockSlides.Any(blockSlide => blockSlide.Id == slide.Value.Id)));

        Assert.Equal(6, deck.Slides.Count);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void UseDeckFormatWhenNoBuildFormatIsSpecified()
    {
        var slide = new Slide { Id = Guid.NewGuid() };
        var deck = new SlideDeck(
            Guid.NewGuid(), "Variant deck", string.Empty, string.Empty, "black",
            new Uri("about:blank"), string.Empty, Transition.Slide, AspectRatio.Widescreen,
            Format.Keynote,
            new[]
            {
                new DeckInclude(slide.Id, IncludeType.Slide, [slide],
                    [new ExclusionCondition(format: Format.Keynote)])
            }.OrderBy(_ => 0));

        var result = deck.SelectVariant();

        Assert.Equal(Format.Keynote, result.Format);
        Assert.Empty(result.Slides);
        Assert.Single(deck.Slides);

        var rebuilt = new SlideDeckBuilder(deck).Build();
        Assert.Equal(Format.Keynote, rebuilt.Format);
        Assert.Single(rebuilt.IncludeEntries);
        Assert.Equal(Format.Keynote, Assert.Single(rebuilt.IncludeEntries[0].ExcludeIf).Format);
        Assert.Single(rebuilt.Slides);
    }
}
