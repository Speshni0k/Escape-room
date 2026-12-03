using System.ComponentModel.DataAnnotations;
using Escape_room.Models;

namespace Escape_room.Areas.Studio.Models
{
    public class ZoneForm
    {
        public int Id { get; set; }
        public int RoomId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = "";

        public ZoneType Type { get; set; }

        [MaxLength(2000), Display(Name = "Text shown on click")]
        public string? Text { get; set; }

        [MaxLength(2000), Display(Name = "Text when solved")]
        public string? SuccessText { get; set; }

        [MaxLength(1000), Display(Name = "Text when the required item is missing")]
        public string? LockedText { get; set; }

        [MaxLength(200), Display(Name = "Correct answer")]
        public string? Answer { get; set; }

        [MaxLength(1000), Display(Name = "Options (one per line)")]
        public string? Options { get; set; }

        [Display(Name = "Step number")]
        public int? StepOrder { get; set; }

        [Display(Name = "Must end up switched on")]
        public bool SwitchTarget { get; set; }

        [Display(Name = "Gives item")]
        public int? GivesItemId { get; set; }

        [Display(Name = "Requires item")]
        public int? RequiresItemId { get; set; }

        [Display(Name = "Required item is used up")]
        public bool ConsumesItem { get; set; }

        [Display(Name = "Solving it opens the next room")]
        public bool CompletesRoom { get; set; }

        [Range(0, 100)] public double X { get; set; }
        [Range(0, 100)] public double Y { get; set; }
        [Range(0.5, 100)] public double Width { get; set; }
        [Range(0.5, 100)] public double Height { get; set; }
    }
}
