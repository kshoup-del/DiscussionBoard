namespace DiscussionBoard.Models
{
    public class Vote
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int? DiscussionThreadId { get; set; }
        public int? PostId { get; set; }
        public int Value { get; set; }
    }
}
