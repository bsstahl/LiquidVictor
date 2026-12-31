using LiquidVictor.Exceptions;
using LiquidVictor.Extensions;

namespace LiquidVictor.Data.YamlFile;

public class SlideDeckReadRepository : Interfaces.ISlideDeckReadRepository
{
    readonly string _repositoryPath;
    readonly string _slideDeckPath;
    readonly string _includeBlocksPath;
    readonly string _slidesPath;
    readonly string _contentItemsPath;

    public SlideDeckReadRepository(string repositoryPath)
    {
        _repositoryPath = repositoryPath;
        _slideDeckPath = System.IO.Path.Combine(_repositoryPath, "SlideDecks");
        _includeBlocksPath = System.IO.Path.Combine(_repositoryPath, "IncludeBlocks");
        _contentItemsPath = System.IO.Path.Combine(_repositoryPath, "ContentItems");
        _slidesPath = System.IO.Path.Combine(_repositoryPath, "Slides");
    }

    public IEnumerable<Guid> GetSlideDeckIds()
    {
        return _slideDeckPath.GetFileIds();
    }

    public IEnumerable<Guid> GetSlideIds()
    {
        return _slidesPath.GetFileIds();
    }

    public IEnumerable<Guid> GetContentItemIds()
    {
        return _contentItemsPath.GetFileIds();
    }

    public Entities.SlideDeck GetSlideDeck(Guid id)
    {
        var existingFileName = _slideDeckPath.FindFileWithId(id);
        if (string.IsNullOrEmpty(existingFileName))
            throw new SlideDeckNotFoundException(id, _slideDeckPath);

        var slideDeckContent = System.IO.File.ReadAllText(existingFileName);
        var slideDeck = SlideDeck.Parse(slideDeckContent);

        var includes = new List<Entities.IncludeBlock>();
        var deckIncludes = new List<Entities.DeckInclude>();
        foreach (var includeBlock in slideDeck.Includes)
        {
            if (!Enum.TryParse<Enumerations.IncludeType>(includeBlock.IncludeType, true, out var includeType)
                || !Enum.IsDefined(includeType))
                throw new InvalidDataException($"Invalid IncludeType '{includeBlock.IncludeType}' in SlideDeck {slideDeck.Id}.");

            var includeId = Guid.Parse(includeBlock.Id);
            if (includeType == Enumerations.IncludeType.Slide)
            {
                var slide = this.GetSlide(includeId);
                includes.Add(new Entities.IncludeBlock(slide));
                deckIncludes.Add(CreateDeckInclude(slideDeck.Id, includeId, includeType, [slide], includeBlock.ExcludeIf));
            }
            else
            {
                var blockSlides = this.GetIncludeBlock(includeId).Slides;
                includes.Add(new Entities.IncludeBlock(blockSlides));
                deckIncludes.Add(CreateDeckInclude(slideDeck.Id, includeId, includeType, blockSlides, includeBlock.ExcludeIf));
            }
        }

        // TODO: Remove this once all Slide Decks have been converted to includes
        if (includes.Count == 0)
        {
            var slides = new List<KeyValuePair<int, Entities.Slide>>();
            int slideIndex = 0;
#pragma warning disable CS0612 // Type or member is obsolete
            foreach (var slideId in slideDeck.SlideIds)
            {
                var slidePair = this.GetSlidePair(slideIndex, slideId.Id);
                slides.Add(slidePair);
                deckIncludes.Add(new Entities.DeckInclude(slideId.Id, Enumerations.IncludeType.Slide, [slidePair.Value]));
                slideIndex++;
            }
#pragma warning restore CS0612 // Type or member is obsolete
            includes = slides.Select(s => new Entities.IncludeBlock(s.Value)).ToList();
        }

        var aspectRatio = Enum.Parse<Enumerations.AspectRatio>(slideDeck.AspectRatio);
        var slideDeckId = Guid.Parse(slideDeck.Id);
        var slideDeckTransition = slideDeck.GetTransition();
        var slideDeckBackgroundTransition = slideDeck.GetBackgroundTransition();
        Guid? slideDeckBackgroundContentId = null;
        if (Guid.TryParse(slideDeck.BackgroundContent, out var parsedBackgroundContentId))
            slideDeckBackgroundContentId = parsedBackgroundContentId;
        Uri slideDeckUri = string.IsNullOrWhiteSpace(slideDeck.SlideDeckUrl) ? new Uri("about:blank") : new Uri(slideDeck.SlideDeckUrl);

        var result = new Entities.SlideDeck(slideDeckId, slideDeck.Title, slideDeck.SubTitle, slideDeck.Presenter,
            slideDeck.ThemeName, slideDeckUri, slideDeck.PrintLinkText, slideDeckTransition, aspectRatio,
            slideDeck.GetFormat(), deckIncludes.OrderBy(i => 0));
        result.BackgroundTransition = slideDeckBackgroundTransition;
        result.BackgroundContent = slideDeckBackgroundContentId.HasValue ? this.GetContentItem(slideDeckBackgroundContentId.Value) : null;
        result.FooterDisplay = slideDeck.GetFooterDisplay();
        result.FooterDisplay = slideDeck.GetFooterDisplay();
        foreach (var resource in slideDeck.Resources)
            result.Resources.Add(new Entities.Resource { Name = resource.Name, Type = resource.Type, Url = resource.Url });

        return result;
    }

    private static Entities.DeckInclude CreateDeckInclude(
        string slideDeckId,
        Guid includeId,
        Enumerations.IncludeType includeType,
        IEnumerable<Entities.Slide> slides,
        IEnumerable<Entities.ExclusionCondition> excludeIf)
    {
        try
        {
            return new Entities.DeckInclude(includeId, includeType, slides, excludeIf);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException(
                $"Invalid ExcludeIf condition on include {includeId} in SlideDeck {slideDeckId}: {ex.Message}",
                ex);
        }
    }

    private KeyValuePair<int, Entities.ContentItem> GetContentItemPair(int contentItemIndex, Guid contentItemId)
    {
        return new KeyValuePair<int, Entities.ContentItem>(contentItemIndex, this.GetContentItem(contentItemId));
    }

    private KeyValuePair<int, Entities.Slide> GetSlidePair(int slideIndex, Guid slideId)
    {
        return new KeyValuePair<int, Entities.Slide>(slideIndex, this.GetSlide(slideId));
    }

    public Entities.Slide GetSlide(Guid id)
    {
        var slidePath = System.IO.Path.Combine(_slidesPath, $"{id}.yaml");
        var slideContent = System.IO.File.ReadAllText(slidePath);
        var slide = Slide.Parse(slideContent);

        int contentItemIndex = 0;
        var contentItems = new List<KeyValuePair<int, Entities.ContentItem>>();
        foreach (var contentItemId in slide.ContentItemIds)
        {
            try
            {
                var contentItemPair = this.GetContentItemPair(contentItemIndex, contentItemId.Id);
                contentItems.Add(contentItemPair);
                contentItemIndex++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unable to load Slide {id} due to error: '{ex.Message}'.");
                throw;
            }
        }

        Guid? backgroundContentItemId = null;
        if (Guid.TryParse(slide.BackgroundContent, out var parsedValue))
            backgroundContentItemId = parsedValue;

        var slideResult = new Entities.Slide()
        {
            Id = id,
            Layout = Enum.Parse<Enumerations.Layout>(slide.Layout),
            Notes = slide.Notes,
            Title = slide.Title,
            TransitionIn = Enum.Parse<Enumerations.Transition>(slide.TransitionIn),
            TransitionOut = Enum.Parse<Enumerations.Transition>(slide.TransitionOut),
            BackgroundTransitionIn = slide.GetBackgroundTransitionIn(),
            BackgroundTransitionOut = slide.GetBackgroundTransitionOut(),
            BackgroundContent = backgroundContentItemId.HasValue ? this.GetContentItem(backgroundContentItemId.Value) : null,
            NeverFullScreen = slide.NeverFullScreen,
            IsSectionHeading = slide.IsSectionHeading,
            ShowFooter = slide.ShowFooter
        };

        contentItems.ForEach(ci => slideResult.ContentItems.Add(ci));

        return slideResult;
    }

    public Entities.ContentItem GetContentItem(Guid id)
    {
        var contentItemPath = System.IO.Path.Combine(_contentItemsPath, $"{id}.yaml");
        var contentItemContent = System.IO.File.ReadAllText(contentItemPath);
        var localContentItem = ContentItem.Parse(contentItemContent);

        var contentItemEntity = new Entities.ContentItem()
        {
            Id = id,
            Alignment = localContentItem.Alignment,
            ContentType = localContentItem.ContentType,
            FileName = localContentItem.FileName,
            Title = localContentItem.Title,
            Content = localContentItem.EncodedContent.DecodeContent(localContentItem.ContentType)
        };
        if (localContentItem.Tags is not null)
        {
            foreach (var tag in localContentItem.Tags)
                contentItemEntity.Tags.Add(tag);
        }

        return contentItemEntity;
    }

    public IEnumerable<Entities.SlideDeck> GetSlideDecks()
    {
        throw new NotImplementedException();
        //var result = new List<Entities.SlideDeck>();
        //var slideDeckIds = this.GetSlideDeckIds();
        //foreach (var slideDeckId in slideDeckIds)
        //{
        //    result.Add(this.GetSlideDeck(slideDeckId));
        //}

        //return result;
    }

    public IEnumerable<Entities.Slide> GetSlides()
    {
        var result = new List<Entities.Slide>();
        var slideIds = this.GetSlideIds();
        foreach (var slideId in slideIds)
        {
            result.Add(this.GetSlide(slideId));
        }
        return result;
    }

    public IEnumerable<Entities.ContentItem> GetContentItems()
    {
        var result = new List<Entities.ContentItem>();
        var contentItemIds = this.GetContentItemIds();
        foreach (var contentItemId in contentItemIds)
        {
            result.Add(this.GetContentItem(contentItemId));
        }
        return result;
    }

    internal static (IEnumerable<Guid> SlideDeckIds, IEnumerable<Guid> SlideIds, IEnumerable<Guid> ContentItemIds) FindDuplicateIds(IEnumerable<Entities.SlideDeck> slideDecks)
    {
        // Materialize the collections up front to avoid re-evaluating lazy enumerables,
        // which could cause multiple builder calls and spurious duplicate detections.
        var deckList = slideDecks.ToList();
        var slideOccurrences = deckList.SelectMany(d => d.Slides).Select(s => s.Value).ToList();
        var duplicateSlideIds = slideOccurrences
            .GroupBy(s => s.Id)
            .Where(g => g.Skip(1).Any(s => !AreEquivalent(s, g.First())))
            .Select(g => g.Key)
            .ToList();
        var slides = slideOccurrences.DistinctBy(s => s.Id).ToList();
        var contentItems = slides.SelectMany(s => s.ContentItems).Select(c => c.Value).ToList();

        var duplicateDeckIds = deckList
            .GroupBy(d => d.Id)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        var duplicateContentItemIds = contentItems
            .GroupBy(c => c.Id)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        return (duplicateDeckIds.ToList(), duplicateSlideIds, duplicateContentItemIds.ToList());
    }

    private static bool AreEquivalent(Entities.Slide left, Entities.Slide right)
    {
        var leftContentItems = left.ContentItems.OrderBy(ci => ci.Key).ToArray();
        var rightContentItems = right.ContentItems.OrderBy(ci => ci.Key).ToArray();

        return left.Title == right.Title
            && left.Layout == right.Layout
            && left.TransitionIn == right.TransitionIn
            && left.TransitionOut == right.TransitionOut
            && left.BackgroundTransitionIn == right.BackgroundTransitionIn
            && left.BackgroundTransitionOut == right.BackgroundTransitionOut
            && left.Notes == right.Notes
            && left.NeverFullScreen == right.NeverFullScreen
            && left.IsSectionHeading == right.IsSectionHeading
            && AreEquivalent(left.BackgroundContent, right.BackgroundContent)
            && leftContentItems.Length == rightContentItems.Length
            && leftContentItems.Zip(rightContentItems).All(items =>
                items.First.Key == items.Second.Key
                && AreEquivalent(items.First.Value, items.Second.Value));
    }

    private static bool AreEquivalent(Entities.ContentItem? left, Entities.ContentItem? right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left is null || right is null)
            return false;

        return left.Id == right.Id
            && left.Content.AsSpan().SequenceEqual(right.Content)
            && left.ContentType == right.ContentType
            && left.FileName == right.FileName
            && left.Title == right.Title
            && left.Alignment == right.Alignment
            && left.Tags.SequenceEqual(right.Tags);
    }

    public IEnumerable<Guid> GetIncludeBlockIds() => throw new NotImplementedException();
    
    public Entities.IncludeBlock GetIncludeBlock(Guid id)
    {
        var includeBlockPath = Path.Combine(_includeBlocksPath, $"{id}.yaml");
        var includeBlockContent = File.ReadAllText(includeBlockPath);
        var localIncludeBlock = IncludeBlock.Parse(id.ToString(), includeBlockContent);

        var includedSlides = localIncludeBlock.SlideIds.Select(i => this.GetSlide(Guid.Parse(i))).OrderBy(i => 0);
        return new Entities.IncludeBlock(includedSlides);
    }

    public IEnumerable<Entities.IncludeBlock> GetIncludeBlocks() => throw new NotImplementedException();
}
