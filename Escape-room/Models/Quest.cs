using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Models
{
    public class Quest
    {
        public int Id { get; set; }
        [MaxLength(450)] public required string AuthorId { get; set; }
        public IdentityUser Author { get; set; } = null!;
        [MaxLength(200)] public required string Title { get; set; }
        public string? Description { get; set; }
        [MaxLength(100)] public string? CoverImage { get; set; }
        public int TimeLimitMinutes { get; set; } = 30;
        public int HintPenaltySeconds { get; set; } = 120;
        public bool IsPublished { get; set; }
        public DateTime CreatedAt { get; set; }

        // Set by moderators; a hidden quest is invisible to everyone except its author and admins.
        public bool IsHidden { get; set; }
        [MaxLength(500)] public string? HiddenReason { get; set; }

        public List<Room> Rooms { get; set; } = [];
        public List<Item> Items { get; set; } = [];
        public List<ItemRecipe> Recipes { get; set; } = [];
    }
}
