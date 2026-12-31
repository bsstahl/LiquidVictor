using System.Linq;
using LiquidVictor.Exceptions;
using LiquidVictor.Extensions;

namespace LiquidVictor.Data.YamlFile;

public class SlideDeckWriteRepository(string sourceFolderPath) : Interfaces.ISlideDeckWriteRepository
{
    private readonly string _sourceFolderPath = System.IO.Path.GetFullPath(sourceFolderPath);

    public void SaveSlideDeck(Entities.SlideDeck slideDeck)
    {
        ArgumentNullException.ThrowIfNull(slideDeck);
        var duplicates = SlideDeckReadRepository.FindDuplicateIds(new[] { slideDeck });
        if (duplicates.SlideIds.Any())
            throw new DuplicateEntityIdException("Slide", duplicates.SlideIds);
        if (duplicates.ContentItemIds.Any())
            throw new DuplicateEntityIdException("ContentItem", duplicates.ContentItemIds);
        var conflictingBlock = slideDeck.IncludeEntries
            .Where(include => include.IncludeType == Enumerations.IncludeType.Block)
            .GroupBy(include => include.Id)
            .FirstOrDefault(group => group
                .Select(include => string.Join(",", include.Slides.Select(slide => slide.Id)))
                .Distinct(StringComparer.Ordinal)
                .Skip(1)
                .Any());
        if (conflictingBlock is not null)
            throw new InvalidOperationException($"Include block '{conflictingBlock.Key}' has conflicting slide lists.");

        if (!System.IO.Directory.Exists(_sourceFolderPath))
            System.IO.Directory.CreateDirectory(_sourceFolderPath);

        var slideDecksPath = System.IO.Path.Combine(_sourceFolderPath, "SlideDecks");
        if (!System.IO.Directory.Exists(slideDecksPath))
            System.IO.Directory.CreateDirectory(slideDecksPath);

        var sd = new SlideDeck()
        {
            Id = slideDeck.Id.ToString(),
            AspectRatio = slideDeck.AspectRatio.ToString(),
            Presenter = slideDeck.Presenter,
            PrintLinkText = slideDeck.PrintLinkText,
            SubTitle = slideDeck.SubTitle,
            ThemeName = slideDeck.ThemeName,
            Title = slideDeck.Title,
            Transition = slideDeck.Transition.ToString(),
            BackgroundTransition = slideDeck.BackgroundTransition.ToString(),
            BackgroundContent = slideDeck.BackgroundContent?.Id.ToString() ?? string.Empty,
            Format = slideDeck.Format.ToString(),
            FooterDisplay = slideDeck.FooterDisplay.ToString(),
            SlideDeckUrl = slideDeck.SlideDeckUrl?.ToString() ?? string.Empty,
            Includes = slideDeck.IncludeEntries
                .Select(include => new Include
                {
                    Id = (include.IncludeType == Enumerations.IncludeType.Slide ? include.Slides[0].Id : include.Id).ToString(),
                    IncludeType = include.IncludeType.ToString(),
                    ExcludeIf = [.. include.ExcludeIf]
                })
                .ToArray(),
            Resources = slideDeck.Resources
                .Select(resource => new Resource { Name = resource.Name, Type = resource.Type, Url = resource.Url })
                .ToArray()
        };

        var slideDeckFileName = GetSlideDeckFileName(slideDeck);
        string slideDeckPath = System.IO.Path.Combine(slideDecksPath, $"{slideDeckFileName}.yaml");

        // Write SlideDeck file
        File.WriteAllText(slideDeckPath, sd.ToString());

        if (slideDeck.BackgroundContent is not null)
            this.SaveContentItem(slideDeck.BackgroundContent);

        foreach (var include in slideDeck.IncludeEntries.Where(include => include.IncludeType == Enumerations.IncludeType.Block).DistinctBy(include => include.Id))
            this.SaveIncludeBlock(include);

        // Write each slide once, even when it appears more than once in the deck.
        foreach (var s in slideDeck.Slides.DistinctBy(s => s.Value.Id))
            this.SaveSlide(s.Value);
    }

    private void SaveIncludeBlock(Entities.DeckInclude include)
    {
        string includeBlocksPath = System.IO.Path.Combine(_sourceFolderPath, "IncludeBlocks");
        Directory.CreateDirectory(includeBlocksPath);

        var block = new IncludeBlock
        {
            SlideIds = include.Slides.Select(slide => slide.Id.ToString()).ToList()
        };
        string includeBlockPath = System.IO.Path.Combine(includeBlocksPath, $"{include.Id}.yaml");
        File.WriteAllText(includeBlockPath, block.ToString());
    }

    public void SaveSlide(Entities.Slide slide)
    {
        ArgumentNullException.ThrowIfNull(slide, nameof(slide));

        string slidesPath = System.IO.Path.Combine(_sourceFolderPath, "Slides");
        if (!System.IO.Directory.Exists(slidesPath))
            System.IO.Directory.CreateDirectory(slidesPath);

        var newSlide = new Slide()
        {
            BackgroundContent = slide.BackgroundContent?.Id.ToString() ?? string.Empty,
            Layout = slide.Layout.ToString(),
            NeverFullScreen = slide.NeverFullScreen,
            IsSectionHeading = slide.IsSectionHeading,
            ShowFooter = slide.ShowFooter,
            Notes = slide.Notes,
            Title = slide.Title,
            TransitionIn = slide.TransitionIn.ToString(),
            TransitionOut = slide.TransitionOut.ToString(),
            BackgroundTransitionIn = slide.BackgroundTransitionIn.ToString(),
            BackgroundTransitionOut = slide.BackgroundTransitionOut.ToString(),
            ContentItemIds = slide.ContentItems.OrderBy(ci => ci.Key).Select(ci => new ChildId(ci.Value.Id, ci.Value.Title)).ToArray()
        };

        // Write slide file
        string slidePath = System.IO.Path.Combine(slidesPath, $"{slide.Id}.yaml");
        File.WriteAllText(slidePath, newSlide.ToString());

        // Write ContentItems
        foreach (var ci in slide.ContentItems)
            this.SaveContentItem(ci.Value);

        if (slide.BackgroundContent is not null)
            this.SaveContentItem(slide.BackgroundContent);
    }

    public void SaveContentItem(Entities.ContentItem contentItem)
    {
        ArgumentNullException.ThrowIfNull(contentItem, nameof(contentItem));

        var ci = new ContentItem()
        {
            Alignment = contentItem.Alignment,
            ContentType = contentItem.ContentType,
            EncodedContent = contentItem.Content.EncodeContent(contentItem.ContentType),
            FileName = contentItem.FileName,
            Title = contentItem.Title,
            Tags = [.. contentItem.Tags]
        };

        string contentItemsPath = System.IO.Path.Combine(_sourceFolderPath, "ContentItems");
        if (!System.IO.Directory.Exists(contentItemsPath))
            System.IO.Directory.CreateDirectory(contentItemsPath);

        // Write ContentItem file
        string contentItemPath = System.IO.Path.Combine(contentItemsPath, $"{contentItem.Id}.yaml");
        File.WriteAllText(contentItemPath, ci.ToString());
    }

    private string GetSlideDeckFileName(Entities.SlideDeck slideDeck)
    {
        // If the slide deck already exists (per the id), use that filename
        // otherwise, use a filename generated from the title and format of the presentation
        var slideDecksPath = System.IO.Path.Combine(_sourceFolderPath, "SlideDecks");
        var existingFilePath = System.IO.Directory.Exists(slideDecksPath)
            ? slideDecksPath.FindFileWithId(slideDeck.Id)
            : string.Empty;

        string result;
        if (string.IsNullOrWhiteSpace(existingFilePath))
        {
            var fullTitle = $"{slideDeck.Title}-{slideDeck.SubTitle}".Trim();
            result = $"{fullTitle}-{slideDeck.Format}".Clean();
            var filePath = System.IO.Path.Combine(slideDecksPath, $"{result}.yaml");
            if (File.Exists(filePath))
                throw new InvalidOperationException($"SlideDeck already exists at '{filePath}'");
        }
        else
        {
            result = System.IO.Path.GetFileNameWithoutExtension(existingFilePath);
        }

        return result;
    }

}
