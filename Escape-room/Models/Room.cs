using System.ComponentModel.DataAnnotations;

namespace Escape_room.Models
{
    public class Room
    {
        public int Id { get; set; }
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        public int Order { get; set; }
        [MaxLength(200)] public required string Title { get; set; }
        public string? Story { get; set; }
        [MaxLength(500)] public required string ImageUrl { get; set; }
        public string? Hint1 { get; set; }
        public string? Hint2 { get; set; }

        public List<Zone> Zones { get; set; } = [];
    }
}
