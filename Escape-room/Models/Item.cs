using System.ComponentModel.DataAnnotations;

namespace Escape_room.Models
{
    public class Item
    {
        public int Id { get; set; }
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        [MaxLength(100)] public required string Name { get; set; }
        [MaxLength(100)] public string? Image { get; set; }
        [MaxLength(1000)] public string? Description { get; set; } // shown when the player examines it
    }
}
