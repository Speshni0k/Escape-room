using System.ComponentModel.DataAnnotations;

namespace Escape_room.Models
{
    // Clickable rectangle on the room image. Coordinates are percents (0-100) of the image size.
    public class Zone
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public Room Room { get; set; } = null!;
        [MaxLength(100)] public required string Name { get; set; }
        public ZoneType Type { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string? Text { get; set; }
        [MaxLength(100)] public string? Answer { get; set; } // lock code, never sent to the browser

        public int? GivesItemId { get; set; }
        public Item? GivesItem { get; set; }
        public int? RequiresItemId { get; set; }
        public Item? RequiresItem { get; set; }
    }
}
