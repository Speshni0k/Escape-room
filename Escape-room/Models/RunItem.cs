namespace Escape_room.Models
{
    // An item in a player's inventory during one run.
    public class RunItem
    {
        public int RunId { get; set; }
        public Run Run { get; set; } = null!;
        public int ItemId { get; set; }
        public Item Item { get; set; } = null!;
    }
}
