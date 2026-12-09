namespace DiscussionBoard.Models;

public record VoteDisplay(
    string Kind,
    int ItemId,
    int Score = 0,
    int Selection = 0,
    int Upvotes = 0,
    int Downvotes = 0);
