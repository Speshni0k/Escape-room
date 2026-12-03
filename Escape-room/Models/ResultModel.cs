namespace Escape_room.Models
{
    public class ResultModel
    {
        public required Run Run { get; init; }
        public required Quest Quest { get; init; }
        public TimeSpan Time { get; init; }
        public int? Rank { get; init; }
        public required List<LeaderboardRow> Leaderboard { get; init; }
        public bool CanRate { get; init; }
        public int? MyStars { get; init; }
    }
}
