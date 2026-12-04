using Escape_room.Services;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Data
{
    // Runs at startup and deletes stored images that no quest, room, zone or item uses any more
    // (for example after an account and its quests were deleted). Images younger than an hour are kept
    // so an upload whose quest/room row is still being saved is not lost.
    public static class ImageCleanup
    {
        public static async Task RunAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var cutoff = DateTime.UtcNow.AddHours(-1);

            var removed = await db.Images
                .Where(i => i.CreatedAt < cutoff
                    && !db.Quests.Any(q => q.CoverImage == i.Name)
                    && !db.Rooms.Any(r => r.Image == i.Name)
                    && !db.Zones.Any(z => z.CloseUpImage == i.Name)
                    && !db.Items.Any(it => it.Image == i.Name))
                .ExecuteDeleteAsync();
            if (removed > 0)
                scope.ServiceProvider.GetRequiredService<ILogger<ImageStorageService>>().LogInformation("Removed {Count} unused images.", removed);
        }
    }
}
