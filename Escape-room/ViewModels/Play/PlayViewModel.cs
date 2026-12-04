using Escape_room.Services;

namespace Escape_room.ViewModels.Play
{
    public class PlayViewModel
    {
        public required Run Run { get; init; }
        public required Quest Quest { get; init; }
        public required Room Room { get; init; }
        public int RoomNumber { get; init; }
        public int RoomCount { get; init; }
        public int SecondsLeft { get; init; }
        public required List<Item> Inventory { get; init; }
        public required List<string> HintsShown { get; init; }
        public int HintsLeft { get; init; }
        public string? Message { get; init; }
        public OutcomeKind MessageKind { get; init; }
        public PuzzleViewModel? Puzzle { get; init; }
        public string? CloseUpImage { get; init; }
        public List<(int Order, string Title)> VisitedRooms { get; init; } = [];
    }
}
