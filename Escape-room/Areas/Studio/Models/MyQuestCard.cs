namespace Escape_room.Areas.Studio.Models
{
    // One tile on the "My quests" page.
    public record MyQuestCard(int Id, string Title, string? CoverImage, int Rooms, int TimeLimitMinutes,
        bool IsPublished, bool IsHidden, string? HiddenReason, int Escapes, double? Rating, int RatingCount, int Reports);
}
