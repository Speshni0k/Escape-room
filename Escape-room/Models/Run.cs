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
        public int CurrentRoomOrder { get; set; }
        public int MaxRoomOrder { get; set; }        // furthest room reached; any room up to it can be revisited
        public int HintsUsed { get; set; }
        public int SequenceProgress { get; set; }   // Step zones clicked correctly in the current room
        public bool MechanismSolved { get; set; }   // current room's mechanism already rewarded

        public List<RunItem> Inventory { get; set; } = [];
        public List<RunZoneState> ZoneStates { get; set; } = [];
        public List<RunRoomHint> RoomHints { get; set; } = [];
    }
}
