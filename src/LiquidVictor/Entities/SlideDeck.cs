using System;
using System.Collections.Generic;
using System.Linq;
using LiquidVictor.Enumerations;

namespace LiquidVictor.Entities
{
    public class SlideDeck(Guid id, string title, string subTitle, string presenter,
         string themeName, Uri? slideDeckUrl, string printLinkText,
         Transition transition, AspectRatio aspectRatio, Format format,
         IOrderedEnumerable<IncludeBlock> includes)
    {
        const string _defaultThemeName = "Black";
        const AspectRatio _defaultAspectRatio = AspectRatio.Widescreen;
        const Transition _defaultTransition = Transition.Slide;
        const Transition _defaultBackgroundTransition = Transition.Fade;

        public SlideDeck()
            : this(Guid.NewGuid(), string.Empty, string.Empty, string.Empty, string.Empty, Array.Empty<IncludeBlock>().OrderBy(i => 0))
        { }

        public SlideDeck(Guid id, string title, string subTitle, string presenter, string printLinkText, IOrderedEnumerable<IncludeBlock> includes)
            : this(id, title, subTitle, presenter, _defaultThemeName, printLinkText, _defaultTransition, _defaultAspectRatio, includes)
        { }

        public SlideDeck(Guid id, string title, string subTitle, string presenter, string themeName, string printLinkText, Transition transition, AspectRatio aspectRatio, IOrderedEnumerable<IncludeBlock> includes)
            : this(id, title, subTitle, presenter, themeName, null, printLinkText, transition, aspectRatio, includes)
        { }

        public SlideDeck(Guid id, string title, string subTitle, string presenter,
            string themeName, Uri? slideDeckUrl, string printLinkText,
            Transition transition, AspectRatio aspectRatio,
            IOrderedEnumerable<IncludeBlock> includes)
                : this(id, title, subTitle, presenter, themeName, slideDeckUrl, 
                      printLinkText, transition, aspectRatio, Format.Session, includes)
        { }

        public SlideDeck(Guid id, string title, string subTitle, string presenter,
         string themeName, string slideDeckUrl, string printLinkText,
         Transition transition, AspectRatio aspectRatio, Format format,
         IOrderedEnumerable<IncludeBlock> includes)
            : this(id, title, subTitle, presenter, themeName, new Uri(slideDeckUrl), printLinkText,
                  transition, aspectRatio, format, includes)
        { }


        public Guid Id { get; protected internal set; } = id;
        public string Title { get; set; } = title;
        public string SubTitle { get; set; } = subTitle;
        public string Presenter { get; set; } = presenter;
        public string ThemeName { get; set; } = themeName;

        public Uri? SlideDeckUrl { get; set; } = slideDeckUrl;
        
        public string PrintLinkText { get; set; } = printLinkText;
        public Transition Transition { get; set; } = transition;
        public Transition BackgroundTransition { get; set; } = _defaultBackgroundTransition;
        public ContentItem? BackgroundContent { get; set; }
        public AspectRatio AspectRatio { get; set; } = aspectRatio;
        public Format Format { get; set; } = format;
        public FooterDisplay FooterDisplay { get; set; } = FooterDisplay.Default;

        internal List<DeckInclude> Includes { get; } = includes
            .SelectMany(include => include.Slides)
            .Select(slide => new DeckInclude(slide.Id, IncludeType.Slide, [slide]))
            .ToList();
        public IReadOnlyList<DeckInclude> IncludeEntries => this.Includes;
        public ICollection<Resource> Resources { get; } = [];

        public SlideDeck(Guid id, string title, string subTitle, string presenter,
             string themeName, Uri? slideDeckUrl, string printLinkText,
             Transition transition, AspectRatio aspectRatio, Format format,
             IOrderedEnumerable<DeckInclude> includes)
            : this(id, title, subTitle, presenter, themeName, slideDeckUrl, printLinkText,
                  transition, aspectRatio, format, Array.Empty<IncludeBlock>().OrderBy(i => 0))
        {
            ArgumentNullException.ThrowIfNull(includes);
            this.Includes.Clear();
            this.Includes.AddRange(includes);
        }

        public ICollection<KeyValuePair<int, Slide>> Slides 
        { 
            get 
            {
                var i = 0;
                var result = new List<KeyValuePair<int, Slide>>();
                foreach (var include in this.Includes)
                    foreach (var slide in include.Slides)
                    {
                        result.Add(new KeyValuePair<int, Slide>(i, slide));
                        i++;
                    }
                return result;
            } 
        }

        public SlideDeck Clone(bool createNewId = true, bool createNewChildIds = false, string newTitle = "")
        {
            var id = createNewId ? Guid.NewGuid() : this.Id;
            var title = string.IsNullOrEmpty(newTitle) ? this.Title : newTitle;

            // Clone includes and produce an IOrderedEnumerable<DeckInclude> preserving original order
            var slideClones = new Dictionary<Guid, Slide>();
            var blockIdClones = new Dictionary<Guid, Guid>();
            var includesClone = this.Includes
                .Select(i => i.Clone(createNewChildIds, slideClones, blockIdClones))
                .OrderBy(i => 0); // stable OrderBy with constant key preserves original order

            var clone = new SlideDeck(id, title, this.SubTitle, this.Presenter, this.ThemeName, this.SlideDeckUrl,
                this.PrintLinkText, this.Transition, this.AspectRatio, this.Format, includesClone)
            {
                BackgroundTransition = this.BackgroundTransition,
                BackgroundContent = this.BackgroundContent?.Clone(createNewChildIds),
                FooterDisplay = this.FooterDisplay
            };

            foreach (var resource in this.Resources)
                clone.Resources.Add(new Resource { Name = resource.Name, Type = resource.Type, Url = resource.Url });

            return clone;
        }

        public SlideDeck SelectVariant(Format? format = null, IEnumerable<string>? flags = null, Uri? slideDeckUrl = null)
        {
            var effectiveFormat = format ?? this.Format;
            if (!Enum.IsDefined(effectiveFormat))
                throw new ArgumentOutOfRangeException(nameof(format), effectiveFormat, "Invalid presentation format.");

            var activeFlags = new HashSet<string>(flags ?? [], StringComparer.OrdinalIgnoreCase);
            var includes = this.Includes
                .Where(include => !include.ExcludeIf.Any(condition => condition.Matches(effectiveFormat, activeFlags)))
                .OrderBy(_ => 0);

            var result = new SlideDeck(this.Id, this.Title, this.SubTitle, this.Presenter, this.ThemeName,
                slideDeckUrl ?? this.SlideDeckUrl, this.PrintLinkText, this.Transition, this.AspectRatio, effectiveFormat, includes)
            {
                BackgroundTransition = this.BackgroundTransition,
                BackgroundContent = this.BackgroundContent,
                FooterDisplay = this.FooterDisplay
            };

            foreach (var resource in this.Resources)
                result.Resources.Add(new Resource { Name = resource.Name, Type = resource.Type, Url = resource.Url });

            return result;
        }
    }
}
