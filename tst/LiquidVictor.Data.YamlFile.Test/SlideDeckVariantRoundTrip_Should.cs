using LiquidVictor.Data.YamlFile;
using LiquidVictor.Builders;
using LiquidVictor.Entities;
using EntitySlideDeck = LiquidVictor.Entities.SlideDeck;
using LiquidVictor.Enumerations;

namespace LiquidVictor.Data.YamlFile.Test;

public class SlideDeckVariantRoundTrip_Should
{
    [Fact]
    [Trait("Category", "Integration")]
    public void PreserveOrderedRepeatedSlideAndBlockIncludesWithExclusions()
    {
        var repositoryPath = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var slide = new SlideBuilder().Id(Guid.NewGuid()).Layout(Layout.FullPage).Build();
        var blockSlides = new[]
        {
            new SlideBuilder().Id(Guid.NewGuid()).Layout(Layout.FullPage).Build(),
            new SlideBuilder().Id(Guid.NewGuid()).Layout(Layout.FullPage).Build()
        };
        var repeatedSlideId = slide.Id;
        var blockId = Guid.NewGuid();
        var deckId = Guid.NewGuid();
        var deck = new EntitySlideDeck(
            deckId, "Variant deck", string.Empty, string.Empty, "black",
            new Uri("about:blank"), string.Empty, Transition.Slide, AspectRatio.Widescreen,
            Format.Workshop,
            new[]
            {
                new DeckInclude(repeatedSlideId, IncludeType.Slide, [slide],
                    [new ExclusionCondition(format: Format.Keynote)]),
                new DeckInclude(repeatedSlideId, IncludeType.Slide, [slide]),
                new DeckInclude(blockId, IncludeType.Block, blockSlides,
                    [new ExclusionCondition(flag: "OmitWorkshopBlock")]),
                new DeckInclude(blockId, IncludeType.Block, blockSlides,
                    [new ExclusionCondition(format: Format.Keynote)])
            }.OrderBy(_ => 0));

        try
        {
            new SlideDeckWriteRepository(repositoryPath).SaveSlideDeck(deck);

            var loaded = new SlideDeckReadRepository(repositoryPath).GetSlideDeck(deckId);

            Assert.Equal(Format.Workshop, loaded.Format);
            Assert.Equal(4, loaded.IncludeEntries.Count);
            Assert.Collection(loaded.IncludeEntries,
                include =>
                {
                    Assert.Equal(repeatedSlideId, include.Id);
                    Assert.Equal(IncludeType.Slide, include.IncludeType);
                    Assert.Equal(Format.Keynote, Assert.Single(include.ExcludeIf).Format);
                },
                include =>
                {
                    Assert.Equal(repeatedSlideId, include.Id);
                    Assert.Equal(IncludeType.Slide, include.IncludeType);
                    Assert.Empty(include.ExcludeIf);
                },
                include =>
                {
                    Assert.Equal(blockId, include.Id);
                    Assert.Equal(IncludeType.Block, include.IncludeType);
                    Assert.Equal("OmitWorkshopBlock", Assert.Single(include.ExcludeIf).Flag);
                    Assert.Equal(blockSlides.Select(item => item.Id), include.Slides.Select(item => item.Id));
                },
                include =>
                {
                    Assert.Equal(blockId, include.Id);
                    Assert.Equal(IncludeType.Block, include.IncludeType);
                    Assert.Equal(Format.Keynote, Assert.Single(include.ExcludeIf).Format);
                    Assert.Equal(blockSlides.Select(item => item.Id), include.Slides.Select(item => item.Id));
                });
        }
        finally
        {
            if (Directory.Exists(repositoryPath))
                Directory.Delete(repositoryPath, recursive: true);
        }
    }
}
