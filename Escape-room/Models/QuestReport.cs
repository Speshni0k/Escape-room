using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Models
{
    // A player's complaint about a quest; one per player per quest.
    public class QuestReport
    {
        public int Id { get; set; }
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        [MaxLength(450)] public required string ReporterId { get; set; }
        public IdentityUser Reporter { get; set; } = null!;
        [MaxLength(500)] public required string Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
