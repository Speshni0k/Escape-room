using System.ComponentModel.DataAnnotations;

namespace Escape_room.Models
{
    public class Quest
    {
        public int Id { get; set; }
        [MaxLength(200)] public required string Title { get; set; }
        public string? Description { get; set; }
        [MaxLength(100)] public string? CoverImage { get; set; }
        public int TimeLimitMinutes { get; set; } = 30;
        public int HintPenaltySeconds { get; set; } = 120;
        public bool IsPublished { get; set; }

        public List<Room> Rooms { get; set; } = [];
        public List<Item> Items { get; set; } = [];
    }
}
