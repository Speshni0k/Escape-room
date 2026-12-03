namespace Escape_room.Areas.Admin.Models
{
    public record BannedUser(string UserId, string Name, string? Email, int Quests);
}
