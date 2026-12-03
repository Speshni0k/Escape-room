using System.ComponentModel.DataAnnotations;
using Escape_room.Models;

namespace Escape_room.Areas.Admin.Models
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

        [MaxLength(100), Display(Name = "Lock code")]
        public string? Answer { get; set; }

        [Display(Name = "Gives item")]
        public int? GivesItemId { get; set; }

        [Display(Name = "Requires item")]
        public int? RequiresItemId { get; set; }

        [Range(0, 100)] public double X { get; set; }
        [Range(0, 100)] public double Y { get; set; }
        [Range(0.5, 100)] public double Width { get; set; }
        [Range(0.5, 100)] public double Height { get; set; }
    }
}
