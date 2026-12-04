namespace Escape_room.ViewModels.Quests
{
    // What a quest tile in a list shows.
    public record QuestCardViewModel(int Id, string Title, string? CoverImage, string Author, int Rooms, int TimeLimitMinutes, int Escapes,
        double? Rating = null, int RatingCount = 0);
}
