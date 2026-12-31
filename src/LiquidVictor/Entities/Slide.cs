using LiquidVictor.Enumerations;
using LiquidVictor.Extensions;
using System;
using System.Collections.Generic;

namespace LiquidVictor.Entities;

public class Slide
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    public Layout Layout { get; set; }

    public Transition TransitionIn { get; set; }
    public Transition TransitionOut { get; set; }
    public Transition BackgroundTransitionIn { get; set; }
    public Transition BackgroundTransitionOut { get; set; }

    public string Notes { get; set; } = string.Empty;

    public ContentItem? BackgroundContent { get; set; }
    public bool NeverFullScreen { get; set; }
    public bool IsSectionHeading { get; set; }

    /// <summary>
    /// Per-slide override for footer visibility. When null, the default for the slide type
    /// is used (hidden if the slide has BackgroundContent, shown otherwise).
    /// Only honored when the SlideDeck's FooterDisplay is Default.
    /// </summary>
    public bool? ShowFooter { get; set; }

    public ICollection<KeyValuePair<int, ContentItem>> ContentItems { get; internal set; } = [];

    public Slide()
    { }

    public Slide(Guid id, string title, Layout layout, ICollection<KeyValuePair<int, ContentItem>> contentItems)
        : this(id, title, layout, Transition.None, Transition.None, string.Empty, null, false, false, contentItems)
    { }

    public Slide(Guid id, string title, Layout layout, Transition transitionIn, Transition transitionOut, 
        string notes, ContentItem? backgroundContent, bool neverFullScreen, 
        ICollection<KeyValuePair<int, ContentItem>> contentItems)
        : this(id, title, layout, transitionIn, transitionOut, notes, backgroundContent, neverFullScreen, false, contentItems)
    { }

    public Slide(Guid id, string title, Layout layout, Transition transitionIn, Transition transitionOut, 
        string notes, ContentItem? backgroundContent, bool neverFullScreen, bool isSectionHeading,
        ICollection<KeyValuePair<int, ContentItem>> contentItems)
    {
        Id = id;
        Title = title;
        Layout = layout;
        TransitionIn = transitionIn;
        TransitionOut = transitionOut;
        Notes = notes;
        BackgroundContent = backgroundContent;
        NeverFullScreen = neverFullScreen;
        IsSectionHeading = isSectionHeading;
        ContentItems = contentItems;
    }

    public Slide Clone(bool createNewId = false)
    {
        return new Slide()
        {
            Id = createNewId ? Guid.NewGuid() : this.Id,
            Title = this.Title,
            Layout = this.Layout,
            TransitionIn = this.TransitionIn,
            TransitionOut = this.TransitionOut,
            BackgroundTransitionIn = this.BackgroundTransitionIn,
            BackgroundTransitionOut = this.BackgroundTransitionOut,
            Notes = this.Notes,
            BackgroundContent = this.BackgroundContent?.Clone(createNewId),
            NeverFullScreen = this.NeverFullScreen,
            IsSectionHeading = this.IsSectionHeading,
            ShowFooter = this.ShowFooter,
            ContentItems = this.ContentItems?.Clone(createNewId) ?? []
        };
    }
}
