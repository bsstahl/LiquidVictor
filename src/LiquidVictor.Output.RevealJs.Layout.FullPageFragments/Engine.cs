using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LiquidVictor.Entities;
using LiquidVictor.Enumerations;
using LiquidVictor.Extensions;
using LiquidVictor.Output.RevealJs.Entities;
using LiquidVictor.Output.RevealJs.Extensions;
using LiquidVictor.Output.RevealJs.Interfaces;

namespace LiquidVictor.Output.RevealJs.Layout.FullPageFragments
{
    public class Engine : ILayoutStrategy
    {
        readonly Markdig.MarkdownPipeline _pipeline;
        readonly Transition _presentationDefaultTransition;
        readonly Transition _presentationDefaultBackgroundTransition;
        readonly ContentItem? _presentationDefaultBackgroundContent;
        readonly FooterDisplay _presentationFooterDisplay;
        readonly BuilderOptions _builderOptions;

        public Engine(Markdig.MarkdownPipeline pipeline, Transition presentationDefaultTransition, Transition presentationDefaultBackgroundTransition, ContentItem? presentationDefaultBackgroundContent, BuilderOptions builderOptions, FooterDisplay presentationFooterDisplay = FooterDisplay.Default)
        {
            _pipeline = pipeline;
            _presentationDefaultTransition = presentationDefaultTransition;
            _presentationDefaultBackgroundTransition = presentationDefaultBackgroundTransition;
            _presentationDefaultBackgroundContent = presentationDefaultBackgroundContent;
            _presentationFooterDisplay = presentationFooterDisplay;
            _builderOptions = builderOptions;
        }

        public string Layout(Slide slide, int zeroBasedIndex)
        {
            ArgumentNullException.ThrowIfNull(slide);

            var sb = new StringBuilder();

            sb.AppendLine(slide.AsStartSlideSection(_presentationDefaultTransition, _presentationDefaultBackgroundTransition, _presentationDefaultBackgroundContent, _presentationFooterDisplay));

            sb.AppendLine(slide.Title.AsTitleBlock(slide.Id));
            sb.AppendLine(slide.Layout.AsComment());
            sb.AppendLine(slide.ContentItems.AsComments());
            sb.AppendLine("<table border=\"0\" width=\"100%\">");
            sb.AppendLine(slide.Notes.AsNotesSection(_pipeline));

            var textContentItems = slide.ContentItems.OrderBy(ci => ci.Key).Where(ci => ci.Value.ContentType.StartsWith("text", StringComparison.OrdinalIgnoreCase));
            var isFirstItem = true;
            foreach (var contentItem in textContentItems)
            {
                // The first item is displayed when the slide loads; subsequent items are revealed one at a time
                sb.AppendLine("<tr><td>");
                sb.AppendLine(contentItem.Value.AsFragmentHtml(_pipeline, !isFirstItem));
                sb.AppendLine("</td></tr>");
                isFirstItem = false;
            }
            sb.AppendLine("</table></section>\r\n");

            return sb.ToString();
        }
    }
}
