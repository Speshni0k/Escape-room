namespace Escape_room.ViewModels.Admin
{
    public record ModerationRowViewModel(int QuestId, string Title, string? CoverImage, string Author, string AuthorId, bool IsPublished, bool IsHidden,
        string? HiddenReason, DateTime CreatedAt, int ReportCount, List<string> Reasons);
}
