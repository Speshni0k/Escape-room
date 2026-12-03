using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Models
{
    // One attempt of one player at one quest.
    public class Run
    {
        public int Id { get; set; }
        [MaxLength(450)] public required string UserId { get; set; }
        public IdentityUser User { get; set; } = null!;
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public RunStatus Status { get; set; }
        public int CurrentRoomOrder { get; set; } = 1;
        public int HintsUsed { get; set; }
        public int HintsUsedInRoom { get; set; }

        public List<RunItem> Inventory { get; set; } = [];
    }
}
