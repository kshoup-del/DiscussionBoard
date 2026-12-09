using System.Security.Claims;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions;

[Authorize]
public class VoteModel(VoteService votes) : PageModel
{
    public IActionResult OnGet() => StatusCode(405);

    public async Task<IActionResult> OnPostAsync(
        [FromRoute] string kind,
        [FromRoute] int itemId,
        [FromForm] int? value)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        if (!ModelState.IsValid ||
            value is not (-1 or 0 or 1) ||
            kind is not ("discussion" or "post"))
        {
            return BadRequest();
        }

        var threadId = await votes.SetVoteAsync(userId, kind, itemId, value.Value);

        if (threadId == null)
            return NotFound();

        return RedirectToPage("/Discussions/Details", new { threadId });
    }
}
