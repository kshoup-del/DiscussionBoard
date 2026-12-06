using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.Models
{
    public class ForumInput
    {
        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string Name { get; set; } = String.Empty;
    }
}
