namespace Escape_room.ViewModels.Profile
{
    public class ProfilePageViewModel
    {
        public required string Name { get; init; }
        public required List<QuestCardViewModel> Quests { get; init; }
        public int Escapes { get; init; }
        public int QuestsEscaped { get; init; }
        public required List<EscapeRowViewModel> RecentEscapes { get; init; }
    }
}
