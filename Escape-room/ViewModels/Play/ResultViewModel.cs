namespace Escape_room.ViewModels.Play
{
    public class ResultViewModel
    {
        public required Run Run { get; init; }
        public required Quest Quest { get; init; }
        public TimeSpan Time { get; init; }
        public int? Rank { get; init; }
        public required List<LeaderboardRowViewModel> Leaderboard { get; init; }
        public bool CanRate { get; init; }
        public int? MyStars { get; init; }
    }
}
