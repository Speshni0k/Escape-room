namespace Escape_room.ViewModels.Admin
{
    public record BannedUserViewModel(string UserId, string Name, string? Email, int Quests);
}
