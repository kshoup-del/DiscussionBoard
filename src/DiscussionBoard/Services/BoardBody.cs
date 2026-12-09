using Microsoft.AspNetCore.Html;
using System.Text.Encodings.Web;

namespace DiscussionBoard.Services;

public static class BoardBody
{
    // A versioned prefix identifies content saved by the editor inside the existing Content column.
    internal const string RichPrefix = "[[discussionboard:rich-v1]]";
    internal const string TextPrefix = "[[discussionboard:text-v1]]";

    internal static string StorePlain(string value) =>
        value.StartsWith(RichPrefix, StringComparison.Ordinal) ||
        value.StartsWith(TextPrefix, StringComparison.Ordinal) ? TextPrefix + value : value;

    internal static string? EditorHtml(string? stored) =>
        stored?.StartsWith(RichPrefix, StringComparison.Ordinal) == true
            ? BoardBodySanitizer.ForDisplay(stored[RichPrefix.Length..]) : null;

    internal static string PlainValue(string? stored) =>
        stored?.StartsWith(TextPrefix, StringComparison.Ordinal) == true
            ? stored[TextPrefix.Length..] : stored ?? "";

    public static string Preview(string? stored)
    {
        var html = EditorHtml(stored);
        return html == null ? PlainValue(stored)
            : BoardBodySanitizer.Prepare(null, html, int.MaxValue)?.Text ?? "";
    }

    public static IHtmlContent Render(string? stored)
    {
        var html = EditorHtml(stored);
        // Only sanitized HTML reaches the rich branch. Encode legacy text before preserving its newlines.
        return new HtmlString(html ?? HtmlEncoder.Default.Encode(
            PlainValue(stored).ReplaceLineEndings("\n")).Replace("&#xA;", "<br>").Replace("\n", "<br>"));
    }
}
