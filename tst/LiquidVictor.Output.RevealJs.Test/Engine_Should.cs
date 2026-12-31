using LiquidVictor.Builders;
using LiquidVictor.Entities;
using LiquidVictor.Enumerations;
using LiquidVictor.Output.RevealJs.Entities;
using LiquidVictor.Output.RevealJs.Generator;

namespace LiquidVictor.Output.RevealJs.Test;

public class Engine_Should
{
    [Fact]
    [Trait("Category", "Integration")]
    public void BuildResourcesSlideAndWriteQrImageWhenEnabled()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");
        Directory.CreateDirectory(templatePath);
        File.WriteAllText(Path.Combine(templatePath, "index.html"), "{SlideSections}");

        try
        {
            var slideDeck = new SlideDeckBuilder()
                .SlideDeckUrl("https://example.com/deck")
                .Slides(new SlidesBuilder()
                    .Add(new SlideBuilder()
                        .Title("Introduction")
                        .Layout(Enumerations.Layout.FullPage)
                        .IsSectionHeading(true)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Intro Content")
                            .ContentType("text/markdown")
                            .Content("# Welcome"))))
                .Build();
            slideDeck.Resources.Add(new Resource { Name = "Guide", Url = "https://example.com/guide" });

            var engine = new Engine(templatePath, new BuilderOptions { BuildTitleSlide = false });
            engine.CreatePresentation(outputPath, slideDeck);

            var html = File.ReadAllText(Path.Combine(outputPath, "index.html"));
            Assert.Contains("Resources", html);
            Assert.Contains("Guide", html);
            Assert.True(
                html.IndexOf("<h1>Index</h1>", StringComparison.Ordinal) > html.IndexOf("Resources", StringComparison.Ordinal),
                "The index slide should follow the generated resources slide.");
            var qrImage = Assert.Single(Directory.EnumerateFiles(Path.Combine(outputPath, "img")));
            Assert.EndsWith(".png", qrImage, StringComparison.OrdinalIgnoreCase);
            var firstQrContent = File.ReadAllBytes(qrImage);
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4e, 0x47 }, firstQrContent.Take(4));

            slideDeck.SlideDeckUrl = new Uri("https://example.com/updated-deck");
            engine.CreatePresentation(outputPath, slideDeck);

            var overwrittenQrImage = Assert.Single(Directory.EnumerateFiles(Path.Combine(outputPath, "img")));
            Assert.Equal(qrImage, overwrittenQrImage);
            Assert.False(firstQrContent.SequenceEqual(File.ReadAllBytes(overwrittenQrImage)));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void SkipResourcesSlideWhenDisabledOrResourcesAreEmpty()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");
        Directory.CreateDirectory(templatePath);
        File.WriteAllText(Path.Combine(templatePath, "index.html"), "{SlideSections}");

        try
        {
            var slideDeck = new SlideDeck();
            var engine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = false,
                BuildResourcesSlide = true
            });
            engine.CreatePresentation(outputPath, slideDeck);
            Assert.DoesNotContain("Resources", File.ReadAllText(Path.Combine(outputPath, "index.html")));

            slideDeck.Resources.Add(new Resource { Name = "Guide", Url = "https://example.com/guide" });
            var disabledOutputPath = Path.Combine(tempRoot, "disabled-output");
            var disabledEngine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = false,
                BuildResourcesSlide = false
            });
            disabledEngine.CreatePresentation(disabledOutputPath, slideDeck);
            Assert.DoesNotContain("Resources", File.ReadAllText(Path.Combine(disabledOutputPath, "index.html")));
            Assert.Empty(Directory.EnumerateFiles(Path.Combine(disabledOutputPath, "img")));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void ApplyDeckBackgroundByDefaultAndAllowSlideOverride()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");

        Directory.CreateDirectory(templatePath);
        File.WriteAllText(
            Path.Combine(templatePath, "index.html"),
            "<html><body><div class=\"slides\">{SlideSections}</div></body></html>");

        try
        {
            var deckBackgroundId = Guid.NewGuid();
            var overrideBackgroundId = Guid.NewGuid();

            var slideDeck = new SlideDeckBuilder()
                .Title("Deck")
                .SubTitle("Subtitle")
                .Presenter("Presenter")
                .ThemeName("moon")
                .PrintLinkText("Print")
                .AspectRatio(AspectRatio.Widescreen)
                .Transition(Transition.Slide)
                .BackgroundTransition(Transition.Fade)
                .BackgroundContent(new ContentItemBuilder()
                    .Id(deckBackgroundId)
                    .Title("Default Background")
                    .FileName("default.png")
                    .ContentType("image/png")
                    .Content([1, 2, 3]))
                .Slides(new SlidesBuilder()
                    .Add(new SlideBuilder()
                        .Title("Uses Default")
                        .Layout(Enumerations.Layout.ImageRight)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Content")
                            .ContentType("text/markdown")
                            .Content("# Slide 1")))
                    .Add(new SlideBuilder()
                        .Title("Uses Override")
                        .Layout(Enumerations.Layout.ImageRight)
                        .BackgroundContent(new ContentItemBuilder()
                            .Id(overrideBackgroundId)
                            .Title("Override Background")
                            .FileName("override.png")
                            .ContentType("image/png")
                            .Content([4, 5, 6]))
                        .ContentItems(new ContentItemBuilder()
                            .Title("Content")
                            .ContentType("text/markdown")
                            .Content("# Slide 2"))))
                .Build();

            var engine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = true,
                MakeSoloImagesFullScreen = false
            });

            engine.CreatePresentation(outputPath, slideDeck);

            var html = File.ReadAllText(Path.Combine(outputPath, "index.html"));
            Assert.Equal(2, CountOccurrences(html, $"data-background='img/{deckBackgroundId}.png'"));
            Assert.Contains($"data-background='img/{overrideBackgroundId}.png'", html);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Theory]
    [Trait("Category", "Integration")]
    [InlineData(FooterDisplay.Default, 2)]
    [InlineData(FooterDisplay.Always, 0)]
    [InlineData(FooterDisplay.Never, 4)]
    public void HideFootersBasedOnDeckAndSlideSettings(FooterDisplay footerDisplay, int expectedHiddenFooterCount)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");

        Directory.CreateDirectory(templatePath);
        File.WriteAllText(
            Path.Combine(templatePath, "index.html"),
            "<html><body><div class=\"slides\">{SlideSections}</div></body></html>");

        try
        {
            var slideDeck = new SlideDeckBuilder()
                .Title("Deck")
                .SubTitle("Subtitle")
                .Presenter("Presenter")
                .PrintLinkText("Print")
                .FooterDisplay(footerDisplay)
                .Slides(new SlidesBuilder()
                    .Add(new SlideBuilder()
                        .Title("Text Slide")
                        .Layout(Enumerations.Layout.FullPage)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Content")
                            .ContentType("text/markdown")
                            .Content("# Slide 1")))
                    .Add(new SlideBuilder()
                        .Layout(Enumerations.Layout.FullPage)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Full Screen Image")
                            .FileName("fullscreen.png")
                            .ContentType("image/png")
                            .Content([1, 2, 3])))
                    .Add(new SlideBuilder()
                        .Title("Text Slide Without Footer")
                        .Layout(Enumerations.Layout.FullPage)
                        .ShowFooter(false)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Content")
                            .ContentType("text/markdown")
                            .Content("# Slide 3"))))
                .Build();

            var engine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = true,
                MakeSoloImagesFullScreen = true
            });

            engine.CreatePresentation(outputPath, slideDeck);

            var html = File.ReadAllText(Path.Combine(outputPath, "index.html"));
            Assert.Equal(expectedHiddenFooterCount, CountOccurrences(html, "data-state=\"hide-footer\""));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static int CountOccurrences(string value, string expected)
    {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(expected, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += expected.Length;
        }

        return count;
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void AddIndexSlideAtEndOfDeck_WhenBuildIndexSlideIsTrueAndSectionHeadingsExist()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");

        Directory.CreateDirectory(templatePath);
        File.WriteAllText(
            Path.Combine(templatePath, "index.html"),
            "<html><body><div class=\"slides\">{SlideSections}</div></body></html>");

        try
        {
            var sectionSlideId = Guid.NewGuid();
            var slideDeck = new SlideDeckBuilder()
                .Title("My Deck")
                .Slides(new SlidesBuilder()
                    .Add(new SlideBuilder()
                        .Id(sectionSlideId)
                        .Title("Introduction")
                        .Layout(Enumerations.Layout.FullPage)
                        .IsSectionHeading(true)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Intro Content")
                            .ContentType("text/markdown")
                            .Content("# Welcome")))
                    .Add(new SlideBuilder()
                        .Title("Regular Slide")
                        .Layout(Enumerations.Layout.FullPage)
                        .IsSectionHeading(false)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Detail")
                            .ContentType("text/markdown")
                            .Content("# Details"))))
                .Build();

            var engine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = false,
                BuildIndexSlide = true
            });

            engine.CreatePresentation(outputPath, slideDeck);

            var html = File.ReadAllText(Path.Combine(outputPath, "index.html"));

            // Verify index slide was generated
            Assert.Contains("<h1>Index</h1>", html);
            Assert.Contains($"<a href=\"#{sectionSlideId}\">Introduction</a>", html);

            // Verify index slide is at the end of the presentation (after regular slide)
            var regularIndex = html.IndexOf("Details", StringComparison.Ordinal);
            var indexSlidePos = html.IndexOf("<h1>Index</h1>", StringComparison.Ordinal);
            Assert.True(indexSlidePos > regularIndex, "Index slide should be added to the end of the deck");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void NotAddIndexSlide_WhenBuildIndexSlideIsFalse()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");

        Directory.CreateDirectory(templatePath);
        File.WriteAllText(
            Path.Combine(templatePath, "index.html"),
            "<html><body><div class=\"slides\">{SlideSections}</div></body></html>");

        try
        {
            var sectionSlideId = Guid.NewGuid();
            var slideDeck = new SlideDeckBuilder()
                .Title("My Deck")
                .Slides(new SlidesBuilder()
                    .Add(new SlideBuilder()
                        .Id(sectionSlideId)
                        .Title("Introduction")
                        .Layout(Enumerations.Layout.FullPage)
                        .IsSectionHeading(true)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Intro Content")
                            .ContentType("text/markdown")
                            .Content("# Welcome"))))
                .Build();

            var engine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = false,
                BuildIndexSlide = false
            });

            engine.CreatePresentation(outputPath, slideDeck);

            var html = File.ReadAllText(Path.Combine(outputPath, "index.html"));

            Assert.DoesNotContain("<h1>Index</h1>", html);
            Assert.DoesNotContain($"href=\"#{sectionSlideId}\"", html);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void NotAddIndexSlide_WhenNoSectionHeadingsExist()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LiquidVictor", Guid.NewGuid().ToString());
        var templatePath = Path.Combine(tempRoot, "template");
        var outputPath = Path.Combine(tempRoot, "output");

        Directory.CreateDirectory(templatePath);
        File.WriteAllText(
            Path.Combine(templatePath, "index.html"),
            "<html><body><div class=\"slides\">{SlideSections}</div></body></html>");

        try
        {
            var slideDeck = new SlideDeckBuilder()
                .Title("My Deck")
                .Slides(new SlidesBuilder()
                    .Add(new SlideBuilder()
                        .Title("Regular Slide")
                        .Layout(Enumerations.Layout.FullPage)
                        .IsSectionHeading(false)
                        .ContentItems(new ContentItemBuilder()
                            .Title("Detail")
                            .ContentType("text/markdown")
                            .Content("# Details"))))
                .Build();

            var engine = new Engine(templatePath, new BuilderOptions
            {
                BuildTitleSlide = false,
                BuildIndexSlide = true
            });

            engine.CreatePresentation(outputPath, slideDeck);

            var html = File.ReadAllText(Path.Combine(outputPath, "index.html"));

            Assert.DoesNotContain("<h1>Index</h1>", html);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }
}
