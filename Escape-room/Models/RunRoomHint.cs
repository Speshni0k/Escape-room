namespace Escape_room.Models
{
    // How many hints a player has taken in one room, so walking back in doesn't charge for the same hint twice.
    public class RunRoomHint
    {
        public int RunId { get; set; }
        public Run Run { get; set; } = null!;
        public int RoomId { get; set; }
        public Room Room { get; set; } = null!;
        public int Count { get; set; }
    }
}
