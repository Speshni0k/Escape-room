namespace Escape_room.ViewModels.Quests
{
    // The star form, shown after an escape and on the quest page. RunId sends the player back to their result.
    public record RateFormViewModel(int QuestId, int? RunId, int? MyStars);
}
