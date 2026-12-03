namespace Escape_room.Models
{
    // What a player has done with one zone during one run.
    public class RunZoneState
    {
        public int RunId { get; set; }
        public Run Run { get; set; } = null!;
        public int ZoneId { get; set; }
        public Zone Zone { get; set; } = null!;
        public bool IsSolved { get; set; }  // puzzle solved or item already taken
        public bool IsOn { get; set; }      // current switch position
    }
}
