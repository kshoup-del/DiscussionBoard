using System.Globalization;
using System.Net;
using AngleSharp.Html.Parser;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Tests.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscussionBoard.Tests.DatabaseAndUI;

/// <summary>
/// Tests discussion and post voting through the web interface and checks the resulting database records.
/// </summary>
public sealed class VotingTests
{
    /// <summary>Verifies that a voter can change and remove a vote while preserving another user's vote.</summary>
    /// <param name="kind">The voting target, either "discussion" or "post".</param>
    /// <returns>A task that completes after checking each vote change.</returns>
    [Theory]
    [InlineData("discussion")]
    [InlineData("post")]
    public async Task VotingChangesReplaceOneRowAndRemovalClearsSelection(string kind)
    {
        using var board = await VotingBoard.CreateAsync(kind);
        using var voter = board.CreateClient("voter");
        using var other = board.CreateClient("other");

        await board.AssertVoteAsync(voter, "voter", score: 0, selection: 0);
        await board.SubmitAsync(voter, 1);
        await board.AssertVoteAsync(voter, "voter", score: 1, selection: 1);

        await board.SubmitAsync(other, 1);
        await board.AssertVoteAsync(voter, "voter", score: 2, selection: 1);

        await board.SubmitAsync(voter, -1);
        await board.AssertVoteAsync(voter, "voter", score: 0, selection: -1);
        await board.AssertVoteAsync(other, "other", score: 0, selection: 1);

        await board.SubmitAsync(voter, 0);
        await board.AssertVoteAsync(voter, "voter", score: 1, selection: 0);
        await board.AssertVoteAsync(other, "other", score: 1, selection: 1);
    }

    [Theory]
    [InlineData("discussion", 1)]
    [InlineData("discussion", -1)]
    [InlineData("post", 1)]
    [InlineData("post", -1)]
    public async Task DuplicateSubmissionsFromStalePagesCountOnce(string kind, int value)
    {
        using var board = await VotingBoard.CreateAsync(kind);
        using var firstTab = board.CreateClient("voter");
        using var secondTab = board.CreateClient("voter");

        var firstForm = await board.GetFormAsync(firstTab);
        var staleForm = await board.GetFormAsync(secondTab);
        await VotingBoard.SubmitFormAsync(firstTab, firstForm, value);
        await VotingBoard.SubmitFormAsync(secondTab, staleForm, value);

        await board.AssertVoteAsync(firstTab, "voter", score: value, selection: value);
        await board.AssertVoteAsync(secondTab, "voter", score: value, selection: value);
    }

    [Theory]
    [InlineData("discussion")]
    [InlineData("post")]
    public async Task DatabaseRejectsSecondVoteForSameUserAndTarget(string kind)
    {
        using var board = await VotingBoard.CreateAsync(kind);
        using var voter = board.CreateClient("voter");
        await board.SubmitAsync(voter, 1);

        using var scope = board.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var existing = await db.Votes.AsNoTracking().SingleAsync();
        db.Votes.Add(new Vote
        {
            UserId = existing.UserId,
            DiscussionThreadId = existing.DiscussionThreadId,
            PostId = existing.PostId,
            Value = -1
        });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var sqlite = Assert.IsType<Microsoft.Data.Sqlite.SqliteException>(error.InnerException);
        Assert.Equal(2067, sqlite.SqliteExtendedErrorCode); // SQLITE_CONSTRAINT_UNIQUE
    }

    private sealed class VotingBoard(
        AuthenticationWebTestFactory factory,
        WebApplicationFactory<Program> app,
        int threadId,
        int itemId,
        string kind) : IDisposable
    {
        public WebApplicationFactory<Program> App { get; } = app;

        /// <summary>Creates a test board with two voters, one discussion, and one reply.</summary>
        /// <param name="kind">The voting target, either "discussion" or "post".</param>
        /// <returns>The initialized board configured for that target.</returns>
        public static async Task<VotingBoard> CreateAsync(string kind)
        {
            var factory = new AuthenticationWebTestFactory(enableTestUser: true);
            await factory.InitializeDatabaseAsync();
            var app = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.AddDataProtection().UseEphemeralDataProtectionProvider()));

            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Users.AddRange(
                new ApplicationUser { Id = "voter", UserName = "voter" },
                new ApplicationUser { Id = "other", UserName = "other" });
            var thread = new DiscussionThread
            {
                Title = "Voting test discussion", Content = "Discussion body",
                ApplicationUserId = "voter", Forum = new Forum { Name = "Voting tests" }
            };
            var post = new Post
            {
                DiscussionThread = thread, ApplicationUserId = "other", Content = "Test reply"
            };
            db.Posts.Add(post);
            await db.SaveChangesAsync();
            return new VotingBoard(factory, app, thread.Id, kind == "post" ? post.Id : thread.Id, kind);
        }

        /// <summary>Creates a signed-in test client with automatic redirects disabled.</summary>
        /// <param name="userId">The test user ID to send with each request.</param>
        /// <returns>A client authenticated as the specified user.</returns>
        public HttpClient CreateClient(string userId)
        {
            var client = App.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
            client.DefaultRequestHeaders.Add(TestUserAuthenticationHandler.UserHeader, userId);
            return client;
        }

        /// <summary>Finds the voting form for the selected discussion or post.</summary>
        /// <param name="client">The client used to load the discussion page.</param>
        /// <returns>The HTML form for the selected target.</returns>
        public async Task<AngleSharp.Dom.IElement> GetFormAsync(HttpClient client)
        {
            var html = await client.GetStringAsync($"/Discussion/{threadId}");
            var document = new HtmlParser().ParseDocument(html);
            return Assert.Single(document.QuerySelectorAll($"form[action='/Discussions/Vote/{kind}/{itemId}']"));
        }

        /// <summary>Loads the current voting form and submits the requested vote.</summary>
        /// <param name="client">The signed-in voter’s client.</param>
        /// <param name="value">The submitted vote, or zero to remove it.</param>
        /// <returns>A task representing the form submission.</returns>
        public async Task SubmitAsync(HttpClient client, int value) =>
            await SubmitFormAsync(client, await GetFormAsync(client), value);

        /// <summary>Posts a vote using the supplied form's action and antiforgery token.</summary>
        /// <param name="client">The client that loaded the form.</param>
        /// <param name="form">The voting form to submit.</param>
        /// <param name="value">The submitted vote, or zero to remove it.</param>
        /// <returns>A task that completes after checking the redirect response.</returns>
        public static async Task SubmitFormAsync(HttpClient client, AngleSharp.Dom.IElement form, int value)
        {
            var token = form.QuerySelector("input[name='__RequestVerificationToken']")?.GetAttribute("value");
            Assert.False(string.IsNullOrWhiteSpace(token));
            using var payload = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token!,
                ["value"] = value.ToString(CultureInfo.InvariantCulture)
            });
            using var response = await client.PostAsync(form.GetAttribute("action"), payload);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        /// <summary>Checks the displayed score, selected button, and stored votes for the target.</summary>
        /// <param name="client">The signed-in client viewing the vote controls.</param>
        /// <param name="user">The user ID whose saved vote is checked.</param>
        /// <param name="score">The expected net score across all voters.</param>
        /// <param name="selection">The user's expected vote, or zero for no vote.</param>
        /// <returns>A task that completes after the page and database checks.</returns>
        public async Task AssertVoteAsync(HttpClient client, string user, int score, int selection)
        {
            var form = await GetFormAsync(client);
            Assert.Equal($"Score: {score}", form.ParentElement!.QuerySelector("span")!.TextContent.Trim());
            Assert.Equal(selection == 1 ? "true" : "false",
                form.QuerySelector("button[value='1']")?.GetAttribute("aria-pressed"));
            Assert.Equal(selection == -1 ? "true" : "false",
                form.QuerySelector("button[value='-1']")?.GetAttribute("aria-pressed"));
            Assert.Equal(selection != 0, form.QuerySelector("button[value='0']") is not null);

            using var scope = App.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rows = await db.Votes.AsNoTracking().ToListAsync();
            Assert.All(rows, row =>
            {
                Assert.Equal(kind == "discussion" ? itemId : (int?)null, row.DiscussionThreadId);
                Assert.Equal(kind == "post" ? itemId : (int?)null, row.PostId);
            });
            Assert.Equal(score, rows.Sum(row => row.Value));
            var userRows = rows.Where(row => row.UserId == user);
            if (selection == 0)
                Assert.Empty(userRows);
            else
                Assert.Equal(selection, Assert.Single(userRows).Value);
        }

        /// <summary>Releases the test application and its database factory.</summary>
        public void Dispose()
        {
            App.Dispose();
            factory.Dispose();
        }
    }
}
