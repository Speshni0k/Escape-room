namespace Escape_room.Models
{
    public class ProfilePageModel
    {
        public required string Name { get; init; }
        public required List<QuestCard> Quests { get; init; }
        public int Escapes { get; init; }
        public int QuestsEscaped { get; init; }
        public required List<EscapeRow> RecentEscapes { get; init; }
    }
}
