namespace Escape_room.Models
{
    // The star form, shown after an escape and on the quest page. RunId sends the player back to their result.
    public record RateForm(int QuestId, int? RunId, int? MyStars);
}
