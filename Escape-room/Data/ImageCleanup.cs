using Escape_room.Services;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Data
{
    // Runs at startup and deletes uploaded files that no quest, room or item uses any more.
    public static class ImageCleanup
    {
        public static async Task RunAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var storage = scope.ServiceProvider.GetRequiredService<ImageStorage>();

            var names = await db.Quests.Where(q => q.CoverImage != null).Select(q => q.CoverImage!)
                .Concat(db.Rooms.Select(r => r.Image))
                .Concat(db.Zones.Where(z => z.CloseUpImage != null).Select(z => z.CloseUpImage!))
                .Concat(db.Items.Where(i => i.Image != null).Select(i => i.Image!))
                .ToListAsync();

            var removed = storage.DeleteUnreferenced(names.ToHashSet());
            if (removed > 0)
                scope.ServiceProvider.GetRequiredService<ILogger<ImageStorage>>().LogInformation("Removed {Count} unused images.", removed);
        }
    }
}
