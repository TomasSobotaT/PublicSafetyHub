using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.AspNetCore.Components;

namespace PublicSafetyHub.Blazor.Helpers;

internal static class MarkdownHelper
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables()
        .Build();

    public static MarkupString RenderSafe(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return default;
        }

        var document = Markdown.Parse(markdown, Pipeline);

        foreach (var link in document.Descendants<LinkInline>().ToArray())
        {
            if (link.IsImage || !UrlHelper.TryCreateHttpUri(link.Url, out var uri))
            {
                link.MoveChildrenAfter(link);
                link.Remove();
                continue;
            }

            link.Url = uri.AbsoluteUri;
            link.GetDynamicUrl = null;
            SetExternalLinkAttributes(link);
        }

        foreach (var link in document.Descendants<AutolinkInline>().ToArray())
        {
            if (link.IsEmail || !UrlHelper.TryCreateHttpUri(link.Url, out var uri))
            {
                link.ReplaceBy(new LiteralInline(link.Url));
                continue;
            }

            link.Url = uri.AbsoluteUri;
            SetExternalLinkAttributes(link);
        }

        return new MarkupString(document.ToHtml(Pipeline));
    }

    private static void SetExternalLinkAttributes(Inline link)
    {
        var attributes = link.GetAttributes();
        attributes.AddProperty("target", "_blank");
        attributes.AddProperty("rel", "noopener noreferrer");
    }
}
