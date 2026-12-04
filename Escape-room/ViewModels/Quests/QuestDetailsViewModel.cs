namespace Escape_room.ViewModels.Quests
{
    public class QuestDetailsViewModel
    {
        public required Quest Quest { get; init; }
        public required string Author { get; init; }
        public int Rooms { get; init; }
        public required List<LeaderboardRowViewModel> Leaderboard { get; init; }
        public int? ActiveRunId { get; init; }
        public bool IsAuthor { get; init; }
        public bool AlreadyReported { get; init; }
        public double? Rating { get; init; }
        public int RatingCount { get; init; }
        public bool HasEscaped { get; init; }
        public int? MyStars { get; init; }
    }
}
