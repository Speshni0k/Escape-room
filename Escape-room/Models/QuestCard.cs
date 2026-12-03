namespace Escape_room.Models
{
    // What a quest tile in a list shows.
    public record QuestCard(int Id, string Title, string? CoverImage, string Author, int Rooms, int TimeLimitMinutes, int Escapes,
        double? Rating = null, int RatingCount = 0);
}
