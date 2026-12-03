namespace Escape_room.Models
{
    // The puzzle form shown to the player. Deliberately has no answer field.
    public record PuzzleView(int ZoneId, string Name, ZoneType Type, string? Text, List<string> Options);
}
