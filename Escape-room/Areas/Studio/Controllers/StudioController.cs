using System.Security.Claims;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Escape_room.Areas.Studio.Controllers
{
    // Base for the quest editor. Any logged-in player can build quests, but only their own:
    // every query goes through MyQuests/MyRooms/MyZones/MyItems, and other people's ids give 404.
    [Area("Studio")]
    [Authorize]
    [RequireProfile]
    public abstract class StudioController(ApplicationDbContext db) : Controller
    {
        protected const long UploadLimit = 6 * 1024 * 1024;

        protected ApplicationDbContext Db { get; } = db;
        protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        protected IQueryable<Quest> MyQuests => Db.Quests.Where(q => q.AuthorId == UserId);
        protected IQueryable<Room> MyRooms => Db.Rooms.Where(r => r.Quest.AuthorId == UserId);
        protected IQueryable<Zone> MyZones => Db.Zones.Where(z => z.Room.Quest.AuthorId == UserId);
        protected IQueryable<Item> MyItems => Db.Items.Where(i => i.Quest.AuthorId == UserId);

        // A picture can come as an uploaded file or as a link; the file wins if both are given.
        // Returns (null, null) when neither was given, so the old picture stays.
        protected async Task<(string? Name, string? Error)> SaveImageAsync(IFormFile? file, string? url)
        {
            var images = HttpContext.RequestServices.GetRequiredService<IImageStorageService>();
            if (file != null) return await images.SaveAsync(file);
            if (string.IsNullOrWhiteSpace(url)) return (null, null);

            var fetcher = HttpContext.RequestServices.GetRequiredService<IRemoteImageService>();
            var (bytes, error) = await fetcher.FetchAsync(url, HttpContext.RequestAborted);
            return bytes == null ? (null, error) : await images.SaveAsync(bytes);
        }
    }
}
