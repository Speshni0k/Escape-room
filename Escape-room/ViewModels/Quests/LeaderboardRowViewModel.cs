namespace Escape_room.ViewModels.Quests
{
    public record LeaderboardRowViewModel(int Rank, string Name, TimeSpan Time, int Hints, string UserId);
}
