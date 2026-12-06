using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Pages.Forums;

[Authorize(Roles = "Admin")]
public class CreateModel : PageModel
{
    private readonly ForumService _forums;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(
        ForumService forums,
        ILogger<CreateModel> logger)
    {
        _forums = forums;
        _logger = logger;
    }

    [BindProperty]
    public ForumInput Input { get; set; } = new();

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Trim input before validating it.
        Input.Name = Input.Name?.Trim() ?? string.Empty;

        ModelState.Remove("Input.Name");
        TryValidateModel(Input, nameof(Input));

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var forum = new Forum
        {
            Name = Input.Name
        };

        try
        {
            await _forums.AddAsync(forum);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to create a forum.");

            ModelState.AddModelError(
                string.Empty,
                "The forum could not be created.");

            return Page();
        }

        return RedirectToPage(
            "/Forums/Details",
            new { id = forum.Id });
    }
}
