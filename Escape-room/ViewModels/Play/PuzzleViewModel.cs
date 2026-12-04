namespace Escape_room.ViewModels.Play
{
    // The puzzle form shown to the player. Deliberately has no answer field.
    public record PuzzleViewModel(int ZoneId, string Name, ZoneType Type, string? Text, List<string> Options);
}
