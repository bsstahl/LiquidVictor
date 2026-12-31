using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using LiquidVictor.Entities;
using LiquidVictor.Enumerations;
using LiquidVictor.Extensions;
using LiquidVictor.Output.RevealJs.Entities;
using LiquidVictor.Output.RevealJs.Extensions;
using LiquidVictor.Output.RevealJs.Interfaces;

namespace LiquidVictor.Output.RevealJs.Layout.ImageRightFragments
{
    public class Engine : ILayoutStrategy
    {
        readonly Markdig.MarkdownPipeline _pipeline;
        readonly Transition _presentationDefaultTransition;
        readonly Transition _presentationDefaultBackgroundTransition;
        readonly ContentItem? _presentationDefaultBackgroundContent;
        readonly FooterDisplay _presentationFooterDisplay;
        // readonly BuilderOptions _builderOptions;

        public Engine(Markdig.MarkdownPipeline pipeline, Transition presentationDefaultTransition, Transition presentationDefaultBackgroundTransition, ContentItem? presentationDefaultBackgroundContent, BuilderOptions _, FooterDisplay presentationFooterDisplay = FooterDisplay.Default)
        {
            _pipeline = pipeline;
            _presentationDefaultTransition = presentationDefaultTransition;
            _presentationDefaultBackgroundTransition = presentationDefaultBackgroundTransition;
            _presentationDefaultBackgroundContent = presentationDefaultBackgroundContent;
            _presentationFooterDisplay = presentationFooterDisplay;
            // _builderOptions = builderOptions;
        }

        public string Layout(Slide slide, int zeroBasedIndex)
        {
            ArgumentNullException.ThrowIfNull(slide);

            var sb = new StringBuilder();

            sb.AppendLine(slide.AsStartSlideSection(_presentationDefaultTransition, _presentationDefaultBackgroundTransition, _presentationDefaultBackgroundContent, _presentationFooterDisplay));

            sb.AppendLine(slide.Title.AsTitleBlock(slide.Id));
            sb.AppendLine(slide.Layout.AsComment());
            sb.AppendLine(slide.ContentItems.AsComments());
            sb.AppendLine(slide.Notes.AsNotesSection(_pipeline));

            sb.Append("<table><tr>");

            sb.AppendLine("<td style=\"vertical-align:top;\">");
            var textContentItems = slide.ContentItems
                .TextContentItems().OrderBy(c => c.Key);
            var isFirstItem = true;
            foreach (var contentItem in textContentItems)
            {
                // The first item is displayed when the slide loads; subsequent items are revealed one at a time
                sb.AppendLine(contentItem.Value.AsFragmentHtml(_pipeline, !isFirstItem));
                isFirstItem = false;
            }
            sb.AppendLine("</td>");

            var imageContentItems = slide.ContentItems
                .ImageContentItems().OrderBy(c => c.Key);

            foreach (var image in imageContentItems)
            {
                sb.AppendLine($"<td style=\"text-align: left;\">");
                sb.Append("<img");
                sb.Append(CultureInfo.CurrentCulture, $" src=\"{image.Value.RelativePathToImage()}\"");
                sb.Append(CultureInfo.CurrentCulture, $" alt=\"{image.Value.FileName}\"");
                sb.AppendLine(" />");
                sb.AppendLine("</td>");
            }

            sb.Append("</tr></table>");
            sb.AppendLine("</section>");

            return sb.ToString();
        }
    }
}
