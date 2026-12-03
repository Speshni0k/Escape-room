namespace Escape_room.Models
{
    public record LeaderboardRow(int Rank, string Name, TimeSpan Time, int Hints, string UserId);
}
