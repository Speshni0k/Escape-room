namespace Escape_room.Areas.Admin.Models
{
    public record ModerationRow(int QuestId, string Title, string Author, string AuthorId, bool IsPublished, bool IsHidden,
        string? HiddenReason, DateTime CreatedAt, int ReportCount, List<string> Reasons);
}
