using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Models
{
    // 1-5 stars from a player who escaped the quest; one per player, can be changed.
    public class QuestRating
    {
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        [MaxLength(450)] public required string UserId { get; set; }
        public IdentityUser User { get; set; } = null!;
        [Range(1, 5)] public int Stars { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
