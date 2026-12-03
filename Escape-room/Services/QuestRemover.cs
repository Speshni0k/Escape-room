using Escape_room.Data;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Services
{
    // Deletes a quest with everything in it, including its image files. Used by authors and moderators.
    public class QuestRemover(ApplicationDbContext db, ImageStorage images)
    {
        public async Task RemoveAsync(int questId)
        {
            var quest = await db.Quests.Include(q => q.Rooms).Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == questId);
            if (quest == null) return;

            var files = quest.Rooms.Select(r => (string?)r.Image).Concat(quest.Items.Select(i => i.Image)).Append(quest.CoverImage).ToList();
            db.Quests.Remove(quest);
            await db.SaveChangesAsync();
            files.ForEach(images.Delete);
        }
    }
}
