using System.Globalization;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Ganss.Xss;

namespace DiscussionBoard.Services;

public static class BoardBodySanitizer
{
    // Cap the markup separately from the visible character limit for a discussion or reply.
    public const int MaxHtmlLength = 128_000;
    // Text feeds previews and text-only views. Html holds the formatting for the full discussion.
    public sealed record Body(string Text, string? Html);

    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer();
        // Start with an empty list, then allow only the elements the editor needs.
        sanitizer.AllowedTags.Clear();
        sanitizer.AllowedTags.UnionWith(new[] {
            "p", "br", "strong", "b", "em", "i", "ul", "ol", "li", "a"
        });
        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.Add("href");
        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedSchemes.UnionWith(new[] { "https", "http" });
        sanitizer.AllowDataAttributes = false;
        return sanitizer;
    }

    private static IElement CleanBody(string html)
    {
        var document = new HtmlParser().ParseDocument(Sanitizer.Sanitize(html));
        var body = document.Body!;
        // Keep the link label when the destination is invalid. Removing href makes the label ordinary text.
        foreach (var element in body.QuerySelectorAll("[href]"))
        {
            var href = element.GetAttribute("href");
            if (element.LocalName != "a" ||
                !Uri.TryCreate(href, UriKind.Absolute, out var uri) ||
                uri.Scheme is not ("https" or "http") || string.IsNullOrEmpty(uri.Host))
                element.RemoveAttribute("href");
            else
                element.SetAttribute("href", uri.AbsoluteUri);
        }
        return body;
    }

    // May also receive a submitted value when an invalid form is redisplayed.
    public static string ForDisplay(string? html) =>
        string.IsNullOrEmpty(html) || html.Length > MaxHtmlLength
            ? string.Empty
            : CleanBody(html).InnerHtml;

    public static Body? Prepare(string? plain, string? html, int maxTextLength)
    {
        string? clean = null;
        string text = plain ?? string.Empty;
        if (html != null)
        {
            if (html.Length > MaxHtmlLength)
                return null;
            var body = CleanBody(html);
            clean = body.InnerHtml;
            if (clean.Length > MaxHtmlLength)
                return null;
            // Derive the plain-text copy from the cleaned document so both stored fields describe the same post.
            var buffer = new StringBuilder();
            AppendText(body, buffer);
            text = buffer.ToString().TrimEnd('\n');
        }

        if (text.Length > maxTextLength)
            return null;
        // An empty editor can submit spaces, line breaks, or invisible Unicode characters.
        // Require at least one character outside these categories before accepting the body.
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Rune.IsWhiteSpace(rune) && Rune.GetUnicodeCategory(rune) is not
                (UnicodeCategory.Control or UnicodeCategory.Format or
                 UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark))
                return new Body(text, clean);
        }
        return null;
    }

    private static void AppendText(INode node, StringBuilder buffer)
    {
        if (node is IText text)
        {
            buffer.Append(text.Data);
            return;
        }

        foreach (var child in node.ChildNodes)
            AppendText(child, buffer);

        // Add line breaks to keep paragraphs and list items separate in the plain-text copy.
        if (node is IElement element && element.LocalName is ("p" or "li" or "br"))
            buffer.Append('\n');
    }
}
