using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

/// <summary>
/// Manages each user's saved vote on a discussion or post.
/// </summary>
/// <param name="db">The database context used to validate targets and save votes.</param>
public class VoteService(ApplicationDbContext db)
{
    /// <summary>
    /// Adds, changes, or removes a user's vote on a discussion or post.
    /// </summary>
    /// <param name="userId">The authenticated voter's user ID.</param>
    /// <param name="kind">The target type, either "discussion" or "post".</param>
    /// <param name="itemId">The ID of the discussion or post being voted on.</param>
    /// <param name="value">1 for an upvote, -1 for a downvote, or 0 to remove the vote.</param>
    /// <returns>
    /// The containing discussion's ID, or null if the target does not exist or is deleted.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The target type or vote value is unsupported.
    /// </exception>
    public async Task<int?> SetVoteAsync(
        string userId, string kind, int itemId, int value)
    {
        if (kind is not ("discussion" or "post"))
            throw new ArgumentOutOfRangeException(nameof(kind));

        if (value is not (-1 or 0 or 1))
            throw new ArgumentOutOfRangeException(nameof(value));

        await using var transaction = await db.Database.BeginTransactionAsync();

        var visibleThreads = db.DiscussionThreads
            .Where(thread => !thread.IsDeleted && !thread.Forum.IsDeleted);

        var userVotes = db.Votes.Where(vote => vote.UserId == userId);

        int? threadId;
        if (kind == "discussion")
        {
            threadId = await visibleThreads
                .Where(thread => thread.Id == itemId)
                .Select(thread => (int?)thread.Id)
                .SingleOrDefaultAsync();

            userVotes = userVotes.Where(vote => vote.DiscussionThreadId == itemId);
        }
        else
        {
            threadId = await db.Posts
                .Where(post => post.Id == itemId && !post.IsDeleted)
                .Where(post => visibleThreads.Any(thread =>
                    thread.Id == post.DiscussionThreadId))
                .Select(post => (int?)post.DiscussionThreadId)
                .SingleOrDefaultAsync();

            userVotes = userVotes.Where(vote => vote.PostId == itemId);
        }

        if (threadId == null)
            return null;

        var existingVote = await userVotes.SingleOrDefaultAsync();

        if (value == 0)
        {
            if (existingVote != null)
                db.Votes.Remove(existingVote);
        }
        else if (existingVote == null)
        {
            db.Votes.Add(new Vote
            {
                UserId = userId,
                DiscussionThreadId = kind == "discussion" ? itemId : null,
                PostId = kind == "post" ? itemId : null,
                Value = value
            });
        }
        else
        {
            existingVote.Value = value;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return threadId;
    }
}
