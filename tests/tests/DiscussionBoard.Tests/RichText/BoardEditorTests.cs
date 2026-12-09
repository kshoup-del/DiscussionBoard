using System.Net;
using AngleSharp.Html.Parser;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using DiscussionBoard.Tests.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DiscussionBoard.Tests.RichText;

public sealed class BoardEditorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("<p><br></p>")]
    [InlineData("<p>&nbsp;&#x200B;</p>")]
    [InlineData("<ul><li> </li></ul>")]
    [InlineData("<img alt='invisible'>")]
    public void RejectsVisuallyEmptyHtml(string html)
    {
        // A nonempty fallback must not let a visually empty rich-text submission pass.
        Assert.Null(BoardBodySanitizer.Prepare("unused fallback", html, 1000));
    }

    [Fact]
    public void KeepsRequiredFormattingAndEnforcesVisibleLength()
    {
        const string html = "<p><strong>B</strong><em>I</em></p><ol><li>One</li></ol>" +
                            "<ul><li>Two</li></ul><p><a href='https://example.org/'>Link</a></p>";
        var result = BoardBodySanitizer.Prepare("", html, 1000);
        Assert.NotNull(result);
        var doc = new HtmlParser().ParseDocument(result!.Html!);
        // Check the HTML structure so escaped tags or a flattened list cannot pass as formatted text.
        foreach (var selector in new[] { "strong", "em", "ol > li", "ul > li", "a[href]" })
            Assert.NotNull(doc.QuerySelector(selector));
        Assert.Null(BoardBodySanitizer.Prepare("", html, 2));
    }

    [Fact]
    public async Task ReplyIsSanitizedInStorageAndInTheNextPageResponse()
    {
        using var factory = new AuthenticationWebTestFactory(enableTestUser: true);
        await factory.InitializeDatabaseAsync();
        const string owner = "rich-text-owner";
        int threadId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Users.Add(new ApplicationUser { Id = owner, UserName = owner });
            var thread = new DiscussionThread {
                Forum = new Forum { Name = "Rich text tests" }, Title = "Discussion",
                Content = "Legacy <em>literal</em>", ApplicationUserId = owner
            };
            db.DiscussionThreads.Add(thread);
            await db.SaveChangesAsync();
            threadId = thread.Id;
        }

        using var client = factory.AuthenticatedClient(owner);
        var page = $"/Discussion/{threadId}";
        var parser = new HtmlParser();
        var initialPage = parser.ParseDocument(await client.GetStringAsync(page));
        // Submit the same antiforgery token a signed-in user receives with the reply form.
        var token = initialPage.QuerySelector("input[name='__RequestVerificationToken']")
            ?.GetAttribute("value");
        Assert.False(string.IsNullOrEmpty(token));

        // Inert fixtures exercise the forbidden attribute and scheme without running code.
        const string html = "<p><strong onclick=''>Demo</strong> " +
                            "<a href='javascript:'>Unsafe link</a> " +
                            "<a href='https://example.org/'>Safe link</a></p>";
        using var response = await client.PostAsync(page + "?handler=Reply",
            new FormUrlEncodedContent(new Dictionary<string, string> {
                ["__RequestVerificationToken"] = token!,
                ["Input.Content"] = "Demo Unsafe link Safe link",
                ["__BoardEditorHtml"] = html
            }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var readScope = factory.Services.CreateScope();
        var readDb = readScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var post = await readDb.Posts.AsNoTracking().SingleAsync(p => p.DiscussionThreadId == threadId);
        Assert.Contains("<strong>Demo</strong>", post.Content);
        var stored = parser.ParseDocument(post.Content);
        var reloaded = parser.ParseDocument(await client.GetStringAsync(page));
        var rendered = reloaded.QuerySelector($"article[data-post-id='{post.Id}'] .post-content");
        Assert.NotNull(rendered);
        // Check both copies. Cleaning the page alone could hide unsafe HTML still stored in SQLite.
        foreach (var body in new[] { stored.Body!, rendered! })
        {
            Assert.Equal("Demo", body.QuerySelector("strong")?.TextContent);
            Assert.Null(body.QuerySelector("[onclick]"));
            var links = body.QuerySelectorAll("a");
            Assert.Null(links.Single(a => a.TextContent == "Unsafe link").GetAttribute("href"));
            Assert.Equal("https://example.org/", links.Single(a => a.TextContent == "Safe link").GetAttribute("href"));
        }
        // The seeded thread contains literal <em> tags. They should appear as text in the page.
        var legacy = reloaded.QuerySelector("#discussion-content");
        Assert.Equal("Legacy <em>literal</em>", legacy?.TextContent.Trim());
        Assert.Null(legacy?.QuerySelector("em"));
    }
}
