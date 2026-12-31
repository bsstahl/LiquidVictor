using LiquidVictor.Builders;
using LiquidVictor.Entities;
using LiquidVictor.Interfaces;

namespace LiquidVictor.Test;

public class SlideDeckBuilder_Build_Should
{
    [Fact]
    [Trait("Category", "Unit")]
    public void PreserveResourcesWhenCloningSlideDeck()
    {
        var slideDeck = new SlideDeck();
        slideDeck.Resources.Add(new Resource { Name = "Guide", Type = "Documentation", Url = "https://example.com/guide" });
        slideDeck.Resources.Add(new Resource { Name = "Community", Url = "https://example.com/community" });

        var clone = slideDeck.Clone(createNewId: false);

        Assert.Collection(clone.Resources,
            resource =>
            {
                Assert.Equal("Guide", resource.Name);
                Assert.Equal("Documentation", resource.Type);
                Assert.Equal("https://example.com/guide", resource.Url);
            },
            resource =>
            {
                Assert.Equal("Community", resource.Name);
                Assert.Equal("Other", resource.Type);
                Assert.Equal("https://example.com/community", resource.Url);
            });
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void ReturnAValidSlideDeck()
    {
        string titleContent = $"# {string.Empty.GetRandom()}";

        var slide = new SlideBuilder()
            .Id(Guid.NewGuid())
            .Title("Title Slide")
            .Layout("ImageRight")
            .TransitionIn("Slide")
            .TransitionOut("PresentationDefault")
            .ContentItems(new ContentItemsBuilder()
                .Add(new ContentItemBuilder()
                    .Id(Guid.NewGuid())
                    .Title("Title Content")
                    .ContentType("text/markdown")
                    .Content(titleContent)))
            .Build();

        var childContentItem = new ContentItemBuilder()
            .Id(Guid.NewGuid())
            .Title(string.Empty.GetRandom())
            .ContentType("text/markdown")
            .Content($"# {string.Empty.GetRandom()}")
            .Build();

        var backgroundContentItem = new ContentItemBuilder()
            .Id(Guid.NewGuid())
            .Title("Deck Background")
            .FileName("background.png")
            .ContentType("image/png")
            .Content([1, 2, 3])
            .Build();

        var slideDeck = new SlideDeckBuilder()
            .Id(Guid.NewGuid())
            .Title(string.Empty.GetRandom())
            .SubTitle(string.Empty.GetRandom())
            .Presenter("Liquid Victor")
            .ThemeName("moon")
            .AspectRatio("Widescreen")
            .Transition("Slide")
            .BackgroundContent(backgroundContentItem)
            .SlideDeckUrl($"https://example.com/{string.Empty.GetRandom()}")
            .Slides(new SlidesBuilder()
                .Add(new SlideBuilder(slide))
                .Add(new SlideBuilder()
                    .Layout("ImageRight")
                    .TransitionIn("PresentationDefault")
                    .TransitionOut("PresentationDefault")
                    .ContentItems(new ContentItemsBuilder()
                        .Add(new ContentItemBuilder()
                            .Id(Guid.NewGuid())
                            .Title("Title Slide")
                            .ContentType("text/markdown")
                            .Content(titleContent))
                        .Add(new ContentItemBuilder(childContentItem)))
            ))
            .Build();

        Assert.NotNull(slideDeck);
        Assert.NotNull(slideDeck.BackgroundContent);
        Assert.Equal(backgroundContentItem.Id, slideDeck.BackgroundContent!.Id);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void ReturnAValidSlideDeckTheIncludesExistingSlides()
    {
        var readRepo = new FakeSlideDeckReadRepository();

        var titleContentTemplate = "## {PresentationTitle}\r\n\r\n#### {PresentationSubtitle}\r\n\r\n***\r\n\r\n### Barry S. Stahl\r\n\r\n### Solution Architect & Developer\r\n\r\n### [@bsstahl@cognitiveinheritance.com](https://fosstodon.org/@Bsstahl)\r\n\r\n### [https://CognitiveInheritance.com](https://cognitiveinheritance.com)\r\n";

        var presentationTitle = string.Empty.GetRandom();
        var presentationSubtitle = string.Empty.GetRandom();
        var titleContent = titleContentTemplate
            .Replace("{PresentationTitle}", presentationTitle)
            .Replace("{PresentationSubtitle}", presentationSubtitle);

        var slideDeckUrl = $"https://{presentationTitle}.azurewebsites.net";

        var favoritesSlide = readRepo.GetSlide(Guid.Parse("636059f9-aa9d-4444-b4ec-dd7f62badd98"));
        var ossSlide = readRepo.GetSlide(Guid.Parse("23528a73-7bc1-4e39-9f2f-c8b9e2cff982"));
        var foundationSlide = readRepo.GetSlide(Guid.Parse("3129a405-82a7-432c-ae55-6f9d2335ab17"));
        var achievementSlide = readRepo.GetSlide(Guid.Parse("39c6410c-3913-410b-abab-984014a15d84"));

        var backgroundContentItem = readRepo.GetContentItem(Guid.Parse("19ae31f8-078b-4bd3-8411-0222b6a09c25"));
        var spacerContentItem = readRepo.GetContentItem(Guid.Parse("685060d8-4205-4db9-b44d-9610a7729e7d"));

        var slideDeck = new SlideDeckBuilder()
            .Title(presentationTitle)
            .SubTitle(presentationSubtitle)
            .Presenter("Liquid Victor")
            .ThemeName("moon")
            .AspectRatio("Widescreen")
            .Transition("Slide")
            .SlideDeckUrl(slideDeckUrl)
            .Slides(new SlidesBuilder()
                .Add(new SlideBuilder()
                    .Layout("ImageRight")
                    .TransitionIn("PresentationDefault")
                    .TransitionOut("PresentationDefault")
                    .BackgroundContent(backgroundContentItem)
                    .ContentItems(new ContentItemsBuilder()
                        .Add(new ContentItemBuilder()
                            .Title("Title Slide")
                            .ContentType("text/markdown")
                            .Content(titleContent))
                        .Add(new ContentItemBuilder(spacerContentItem))))
                .Add(new SlideBuilder(favoritesSlide))
                .Add(new SlideBuilder(ossSlide))
                .Add(new SlideBuilder(foundationSlide))
                .Add(new SlideBuilder(achievementSlide)))
            .Build();

        Assert.NotNull(slideDeck);

    }

    [Fact]
    [Trait("Category", "Unit")]
    public void SuccessfullySaveANewSlide()
    {
        var writeRepo = new FakeSlideDeckWriteRepository();

        var contentItemTitle = string.Empty.GetRandom();

        var contentItemBuilder = new ContentItemBuilder()
            .FileName($"http://example.com/{string.Empty.GetRandom()}")
            .Title(contentItemTitle)
            .ContentType("text/markdown")
            .Content($"# {string.Empty.GetRandom()}");

        var slideTitle = $"# {contentItemTitle}";
        string notes = string.Empty.GetRandom();

        var slideLayout = Enum.GetNames<Enumerations.Layout>().GetRandom();

        var slide = new SlideBuilder()
            .Title(slideTitle)
            .Layout(slideLayout)
            .Notes(notes)
            .ContentItems(contentItemBuilder)
            .Build();

        writeRepo.SaveSlide(slide);

        Assert.NotNull(writeRepo.LastSavedSlide);
        Assert.Equal(slide.Id, writeRepo.LastSavedSlide!.Id);
    }

    [Theory]
    [Trait("Category", "Unit")]
    [InlineData(true)]
    [InlineData(false)]
    public void SuccessfullyBuildSlideWithIsSectionHeading(bool isSectionHeading)
    {
        var slide = new SlideBuilder()
            .Title("Section")
            .Layout(Enumerations.Layout.FullPage)
            .IsSectionHeading(isSectionHeading)
            .Build();

        Assert.Equal(isSectionHeading, slide.IsSectionHeading);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void SetAndClearSectionHeadingWithFluentBuilder()
    {
        var builder = new SlideBuilder().IsSectionHeading();

        Assert.True(builder.Build().IsSectionHeading);
        Assert.False(builder.IsSectionHeading(false).Build().IsSectionHeading);
    }

    private sealed class FakeSlideDeckReadRepository : ISlideDeckReadRepository
    {
        private readonly Dictionary<Guid, Slide> _slides;
        private readonly Dictionary<Guid, ContentItem> _contentItems;

        public FakeSlideDeckReadRepository()
        {
            _slides = new Dictionary<Guid, Slide>
            {
                [Guid.Parse("636059f9-aa9d-4444-b4ec-dd7f62badd98")] = new SlideBuilder()
                    .Id(Guid.Parse("636059f9-aa9d-4444-b4ec-dd7f62badd98"))
                    .Title("Favorites")
                    .Layout("ImageRight")
                    .TransitionIn("PresentationDefault")
                    .TransitionOut("PresentationDefault")
                    .ContentItems(new ContentItemBuilder()
                        .Id(Guid.NewGuid())
                        .Title("Favorites Content")
                        .ContentType("text/markdown")
                        .Content("# Favorites"))
                    .Build(),
                [Guid.Parse("23528a73-7bc1-4e39-9f2f-c8b9e2cff982")] = new SlideBuilder()
                    .Id(Guid.Parse("23528a73-7bc1-4e39-9f2f-c8b9e2cff982"))
                    .Title("OSS")
                    .Layout("ImageRight")
                    .TransitionIn("PresentationDefault")
                    .TransitionOut("PresentationDefault")
                    .ContentItems(new ContentItemBuilder()
                        .Id(Guid.NewGuid())
                        .Title("OSS Content")
                        .ContentType("text/markdown")
                        .Content("# OSS"))
                    .Build(),
                [Guid.Parse("3129a405-82a7-432c-ae55-6f9d2335ab17")] = new SlideBuilder()
                    .Id(Guid.Parse("3129a405-82a7-432c-ae55-6f9d2335ab17"))
                    .Title("Foundation")
                    .Layout("ImageRight")
                    .TransitionIn("PresentationDefault")
                    .TransitionOut("PresentationDefault")
                    .ContentItems(new ContentItemBuilder()
                        .Id(Guid.NewGuid())
                        .Title("Foundation Content")
                        .ContentType("text/markdown")
                        .Content("# Foundation"))
                    .Build(),
                [Guid.Parse("39c6410c-3913-410b-abab-984014a15d84")] = new SlideBuilder()
                    .Id(Guid.Parse("39c6410c-3913-410b-abab-984014a15d84"))
                    .Title("Achievements")
                    .Layout("ImageRight")
                    .TransitionIn("PresentationDefault")
                    .TransitionOut("PresentationDefault")
                    .ContentItems(new ContentItemBuilder()
                        .Id(Guid.NewGuid())
                        .Title("Achievements Content")
                        .ContentType("text/markdown")
                        .Content("# Achievements"))
                    .Build()
            };

            _contentItems = new Dictionary<Guid, ContentItem>
            {
                [Guid.Parse("19ae31f8-078b-4bd3-8411-0222b6a09c25")] = new ContentItemBuilder()
                    .Id(Guid.Parse("19ae31f8-078b-4bd3-8411-0222b6a09c25"))
                    .Title("Background")
                    .ContentType("image/png")
                    .Content("https://example.com/background.png")
                    .Build(),
                [Guid.Parse("685060d8-4205-4db9-b44d-9610a7729e7d")] = new ContentItemBuilder()
                    .Id(Guid.Parse("685060d8-4205-4db9-b44d-9610a7729e7d"))
                    .Title("Spacer")
                    .ContentType("text/markdown")
                    .Content(" ")
                    .Build()
            };
        }

        public ContentItem GetContentItem(Guid id) =>
            _contentItems.TryGetValue(id, out var item)
                ? item
                : throw new ArgumentException($"Content item '{id}' was not found.", nameof(id));
        public Slide GetSlide(Guid id) =>
            _slides.TryGetValue(id, out var slide)
                ? slide
                : throw new ArgumentException($"Slide '{id}' was not found.", nameof(id));
        public SlideDeck GetSlideDeck(Guid id) => throw new NotSupportedException("Fake read repository does not provide slide decks for this test.");
        public IEnumerable<Guid> GetSlideDeckIds() => throw new NotSupportedException("Fake read repository does not provide slide deck ids for this test.");
        public IEnumerable<Guid> GetSlideIds() => _slides.Keys;
        public IEnumerable<Guid> GetContentItemIds() => _contentItems.Keys;
        public IEnumerable<SlideDeck> GetSlideDecks() => throw new NotSupportedException("Fake read repository does not provide slide decks for this test.");
        public IEnumerable<Slide> GetSlides() => _slides.Values;
        public IEnumerable<ContentItem> GetContentItems() => _contentItems.Values;
        public IncludeBlock GetIncludeBlock(Guid id) => throw new NotSupportedException("Fake read repository does not provide include blocks for this test.");
        public IEnumerable<Guid> GetIncludeBlockIds() => throw new NotSupportedException("Fake read repository does not provide include block ids for this test.");
        public IEnumerable<IncludeBlock> GetIncludeBlocks() => throw new NotSupportedException("Fake read repository does not provide include blocks for this test.");
    }

    private sealed class FakeSlideDeckWriteRepository : ISlideDeckWriteRepository
    {
        public Slide? LastSavedSlide { get; private set; }

        public void SaveSlideDeck(SlideDeck slideDeck) =>
            throw new NotSupportedException("Fake write repository does not provide SlideDeck saves for this test.");

        public void SaveSlide(Slide slide)
        {
            LastSavedSlide = slide;
        }

        public void SaveContentItem(ContentItem contentItem) =>
            throw new NotSupportedException("Fake write repository does not provide ContentItem saves for this test.");
    }
}
