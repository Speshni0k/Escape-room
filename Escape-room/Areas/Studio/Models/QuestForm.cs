using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Studio.Models
{
    public class QuestForm
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = "";

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Range(1, 240), Display(Name = "Time limit (minutes)")]
        public int TimeLimitMinutes { get; set; } = 30;

        [Range(0, 3600), Display(Name = "Hint penalty (seconds)")]
        public int HintPenaltySeconds { get; set; } = 120;

        [Display(Name = "Published")]
        public bool IsPublished { get; set; }

        [Display(Name = "Cover image")]
        public IFormFile? Cover { get; set; }

        [MaxLength(2000), Display(Name = "…or a link to a picture")]
        public string? CoverUrl { get; set; }

        public string? CurrentCover { get; set; }
    }
}
