using System.Security.Claims;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Pages.Discussions;

[Authorize]
public class VoteModel(ApplicationDbContext db) : PageModel
{
    public IActionResult OnGet() => StatusCode(405);

    public async Task<IActionResult> OnPostAsync(
        [FromRoute] string kind, [FromRoute] int itemId, [FromForm] int? value)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        if (!ModelState.IsValid || value is not (-1 or 0 or 1))
            return BadRequest();

        if (kind is not ("discussion" or "post"))
            return BadRequest();

        // SQLite serializes writers. Validate the target and change the vote
        // inside the same transaction, including on simultaneous submissions.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var visibleThreads = db.DiscussionThreads
            .Where(t => !t.IsDeleted && !t.Forum.IsDeleted);

        int? threadId;
        var votes = db.Votes.Where(v => v.UserId == userId);
        if (kind == "discussion")
        {
            threadId = await visibleThreads.Where(t => t.Id == itemId)
                .Select(t => (int?)t.Id).SingleOrDefaultAsync();
            votes = votes.Where(v => v.DiscussionThreadId == itemId);
        }
        else
        {
            threadId = await db.Posts.Where(p => p.Id == itemId && !p.IsDeleted)
                .Where(p => visibleThreads.Any(t => t.Id == p.DiscussionThreadId))
                .Select(p => (int?)p.DiscussionThreadId).SingleOrDefaultAsync();
            votes = votes.Where(v => v.PostId == itemId);
        }

        if (threadId == null)
            return NotFound();

        var vote = await votes.SingleOrDefaultAsync();
        if (value == 0)
        {
            if (vote != null)
                db.Votes.Remove(vote);
        }
        else if (vote == null)
        {
            db.Votes.Add(new Vote
            {
                UserId = userId,
                DiscussionThreadId = kind == "discussion" ? itemId : null,
                PostId = kind == "post" ? itemId : null,
                Value = value.Value
            });
        }
        else
        {
            vote.Value = value.Value;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToPage("/Discussions/Details", new { threadId });
    }
}
