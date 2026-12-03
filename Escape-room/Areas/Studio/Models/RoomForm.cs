using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Studio.Models
{
    public class RoomForm
    {
        public int Id { get; set; }
        public int QuestId { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = "";

        [MaxLength(4000)]
        public string? Story { get; set; }

        [MaxLength(1000), Display(Name = "Hint 1")]
        public string? Hint1 { get; set; }

        [MaxLength(1000), Display(Name = "Hint 2")]
        public string? Hint2 { get; set; }

        [MaxLength(2000), Display(Name = "Text when the mechanism is solved")]
        public string? MechanismText { get; set; }

        [Display(Name = "Mechanism gives item")]
        public int? MechanismGivesItemId { get; set; }

        [Display(Name = "Mechanism opens the next room")]
        public bool MechanismCompletesRoom { get; set; }

        [Display(Name = "Scene image (16:9)")]
        public IFormFile? Image { get; set; }

        [MaxLength(2000), Display(Name = "…or a link to a picture")]
        public string? ImageUrl { get; set; }

        public string? CurrentImage { get; set; }
    }
}
