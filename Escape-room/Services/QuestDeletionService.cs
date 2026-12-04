using Escape_room.Data;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Services
{
    // Deletes a quest with everything in it, including its image files. Used by authors and moderators.
    public class QuestDeletionService(ApplicationDbContext db, IImageStorageService images) : IQuestDeletionService
    {
        public async Task DeleteQuestAsync(int questId)
        {
            var quest = await db.Quests.Include(q => q.Rooms).ThenInclude(r => r.Zones).Include(q => q.Items)
                .AsSplitQuery().FirstOrDefaultAsync(q => q.Id == questId);
            if (quest == null) return;

            var files = quest.Rooms.Select(r => (string?)r.Image)
                .Concat(quest.Rooms.SelectMany(r => r.Zones).Select(z => z.CloseUpImage))
                .Concat(quest.Items.Select(i => i.Image))
                .Append(quest.CoverImage).ToList();
            db.Quests.Remove(quest);
            await db.SaveChangesAsync();
            await images.DeleteAsync(files);
        }
    }
}
