using System.ComponentModel.DataAnnotations;

namespace Escape_room.DTOs.Studio
{
    public class ItemFormDto
    {
        public int Id { get; set; }
        public int QuestId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = "";

        [MaxLength(1000), Display(Name = "Description (shown when the player examines it)")]
        public string? Description { get; set; }

        public IFormFile? Image { get; set; }

        [MaxLength(2000), Display(Name = "Link to a picture")]
        public string? ImageUrl { get; set; }

        public string? CurrentImage { get; set; }
    }
}
