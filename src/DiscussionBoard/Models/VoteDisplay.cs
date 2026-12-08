namespace DiscussionBoard.Models;

public record VoteDisplay(string Kind, int ItemId, int Score = 0, int Selection = 0);
