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

        public string? Text { get; set; }          // shown on click
        public string? SuccessText { get; set; }   // shown when a puzzle is solved
        public string? LockedText { get; set; }    // shown when the required item is missing
        [MaxLength(100)] public string? CloseUpImage { get; set; } // picture shown on click: a note, a map, an engraving

        [MaxLength(200)] public string? Answer { get; set; } // never sent to the browser
        public string? Options { get; set; }       // Choice: one option per line

        public int? StepOrder { get; set; }        // Step: position in the sequence (1, 2, 3...)
        public bool SwitchTarget { get; set; }     // Switch: position needed to solve (true = on)

        public int? GivesItemId { get; set; }
        public Item? GivesItem { get; set; }
        public int? RequiresItemId { get; set; }
        public Item? RequiresItem { get; set; }
        public bool ConsumesItem { get; set; }     // required item disappears when used
        public bool CompletesRoom { get; set; }    // solving it opens the next room
    }
}
