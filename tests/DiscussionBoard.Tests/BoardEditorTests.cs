using AngleSharp.Html.Parser;
using DiscussionBoard.Services;

namespace DiscussionBoard.Tests.Starter
{
    public sealed class BoardEditorTests
    {
        [Fact]
        public void KeepsBoldTextAndSafeLinks()
        {
            const string html =
                "<strong>Hello</strong> <a href='https://example.org/'>Website</a>";

            var result = BoardBodySanitizer.Prepare("", html, 1000);
            Assert.NotNull(result?.Html);

            var page = new HtmlParser().ParseDocument(result.Html);

            Assert.Equal("Hello", page.QuerySelector("strong")?.TextContent);
            Assert.Equal("https://example.org/", page.QuerySelector("a")?.GetAttribute("href"));
        }

        [Theory]
        [InlineData("<p>Keep me</p><script></script>", "script")]
        [InlineData("<p onclick='unused'>Keep me</p>", "[onclick]")]
        [InlineData("<a href='javascript:void(0)'>Keep me</a>", "a[href]")]
        public void RemovesUnsafeMarkupAndKeepsVisibleText(string html, string unsafeSelector)
        {
            var result = BoardBodySanitizer.Prepare("", html, 1000);
            Assert.NotNull(result?.Html);

            var page = new HtmlParser().ParseDocument(result.Html);

            Assert.Equal("Keep me", page.Body?.TextContent);
            Assert.Null(page.QuerySelector(unsafeSelector));
        }
        [Fact]
        public void RejectsEmptyParagraph()
        {
            var result = BoardBodySanitizer.Prepare("", "<p><br></p>", 1000);

            Assert.Null(result);
        }

        [Fact]
        public void RejectsTextOverTheLimit()
        {
            var result = BoardBodySanitizer.Prepare("", "<strong>Hello!</strong>", 5);

            Assert.Null(result);
        }

        [Fact]
        public void AcceptsFormattedTextAtTheLimit()
        {
            var result = BoardBodySanitizer.Prepare("", "<strong>Hello</strong>", 5);

            Assert.NotNull(result);
            Assert.Equal("Hello", result.Text);
        }
    }
}
