namespace Escape_room.ViewModels.Studio
{
    // One tile on the "My quests" page.
    public record MyQuestCardViewModel(int Id, string Title, string? CoverImage, int Rooms, int TimeLimitMinutes,
        bool IsPublished, bool IsHidden, string? HiddenReason, int Escapes, double? Rating, int RatingCount, int Reports);
}
