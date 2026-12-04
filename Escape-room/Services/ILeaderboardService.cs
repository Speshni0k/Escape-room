using Escape_room.Models;
using Escape_room.ViewModels.Quests;

namespace Escape_room.Services
{
    // Ranks the best escape of every player for a quest.
    public interface ILeaderboardService
    {
        Task<List<LeaderboardRowViewModel>> ForQuestAsync(Quest quest);
    }
}
