namespace Escape_room.Game
{
    // Result of one player action: what to tell the player, whether the room is done,
    // and which puzzle form to show (if any).
    public record GameOutcome(string Text, OutcomeKind Kind, bool RoomCompleted = false, int? PuzzleZoneId = null);
}
