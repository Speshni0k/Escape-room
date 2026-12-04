using Escape_room.Data;
using Escape_room.Models;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Services
{
    // Best escape of every player for one quest (the author's own runs don't count).
    public class LeaderboardService(ApplicationDbContext db) : ILeaderboardService
    {
        // shortcut: loads all won runs of the quest and ranks them in memory; move ranking into SQL if a quest gets thousands of escapes.
        public async Task<List<LeaderboardRowViewModel>> ForQuestAsync(Quest quest)
        {
            var runs = await db.Runs.AsNoTracking()
                .Where(r => r.QuestId == quest.Id && r.Status == RunStatus.Won && r.UserId != quest.AuthorId)
                .Select(r => new { r.UserId, r.StartedAt, r.FinishedAt, r.HintsUsed })
                .ToListAsync();
            var names = await db.Profiles.AsNoTracking()
                .Where(p => runs.Select(r => r.UserId).Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, p => p.DisplayName);

            return runs
                .Select(r => new { r.UserId, r.HintsUsed, Time = GameEngine.Score(new Run { UserId = r.UserId, StartedAt = r.StartedAt, FinishedAt = r.FinishedAt, HintsUsed = r.HintsUsed }, quest) })
                .GroupBy(r => r.UserId)
                .Select(g => g.OrderBy(r => r.Time).First())
                .OrderBy(r => r.Time)
                .Select((r, i) => new LeaderboardRowViewModel(i + 1, names.GetValueOrDefault(r.UserId, "player"), r.Time, r.HintsUsed, r.UserId))
                .ToList();
        }
    }
}
