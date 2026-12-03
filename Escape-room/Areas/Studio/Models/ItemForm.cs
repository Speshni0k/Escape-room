using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Studio.Models
{
    public class ItemForm
    {
        public int Id { get; set; }
        public int QuestId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = "";

        [MaxLength(1000), Display(Name = "Description (shown when the player examines it)")]
        public string? Description { get; set; }

        public IFormFile? Image { get; set; }

        public string? CurrentImage { get; set; }
    }
}
