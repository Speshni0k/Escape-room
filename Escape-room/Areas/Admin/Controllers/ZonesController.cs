using Escape_room.Areas.Admin.Models;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Admin.Controllers
{
    // Zone editor without JavaScript: the scene is an <input type="image">, the first click
    // remembers a corner, the second click creates the rectangle.
    public class ZonesController(ApplicationDbContext db) : AdminController
    {
        private static string CornerKey(int roomId) => $"Corner{roomId}";

        public async Task<IActionResult> Index(int roomId)
        {
            var room = await db.Rooms.AsNoTracking().Include(r => r.Zones.OrderBy(z => z.Id))
                .FirstOrDefaultAsync(r => r.Id == roomId);
            if (room == null) return NotFound();
            ViewData["Corner"] = TempData.Peek(CornerKey(roomId)) as string;
            return View(room);
        }

        [HttpPost]
        public async Task<IActionResult> Click(int roomId, [FromForm(Name = "scene.x")] int x, [FromForm(Name = "scene.y")] int y)
        {
            if (!await db.Rooms.AnyAsync(r => r.Id == roomId)) return NotFound();
            x = Math.Clamp(x, 0, SceneGeometry.Width);
            y = Math.Clamp(y, 0, SceneGeometry.Height);

            if (TempData[CornerKey(roomId)] is not string corner)
            {
                TempData[CornerKey(roomId)] = $"{x},{y}";
                return RedirectToAction(nameof(Index), new { roomId });
            }

            var parts = corner.Split(',');
            var (zx, zy, zw, zh) = SceneGeometry.RectFromCorners(int.Parse(parts[0]), int.Parse(parts[1]), x, y);
            if (zw < 0.5 || zh < 0.5)
            {
                TempData["Error"] = "The zone is too small. Click two opposite corners.";
                return RedirectToAction(nameof(Index), new { roomId });
            }

            var count = await db.Zones.CountAsync(z => z.RoomId == roomId);
            var zone = new Zone { RoomId = roomId, Name = $"Zone {count + 1}", Type = ZoneType.Clue, X = zx, Y = zy, Width = zw, Height = zh };
            db.Zones.Add(zone);
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Edit), new { id = zone.Id });
        }

        [HttpPost]
        public IActionResult CancelCorner(int roomId)
        {
            TempData.Remove(CornerKey(roomId));
            return RedirectToAction(nameof(Index), new { roomId });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var zone = await db.Zones.Include(z => z.Room).FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            await SetItemsAsync(zone.Room.QuestId);
            ViewData["Room"] = zone.Room;
            return View(new ZoneForm
            {
                Id = zone.Id,
                RoomId = zone.RoomId,
                Name = zone.Name,
                Type = zone.Type,
                Text = zone.Text,
                Answer = zone.Answer,
                GivesItemId = zone.GivesItemId,
                RequiresItemId = zone.RequiresItemId,
                X = Math.Round(zone.X, 2),
                Y = Math.Round(zone.Y, 2),
                Width = Math.Round(zone.Width, 2),
                Height = Math.Round(zone.Height, 2),
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, ZoneForm form)
        {
            var zone = await db.Zones.Include(z => z.Room).FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            form.Id = id;
            form.RoomId = zone.RoomId;

            // Items must belong to the same quest; ids from the form are not trusted.
            var questItems = await db.Items.Where(i => i.QuestId == zone.Room.QuestId).Select(i => i.Id).ToListAsync();
            if (form.GivesItemId is int g && !questItems.Contains(g)) ModelState.AddModelError(nameof(form.GivesItemId), "Unknown item.");
            if (form.RequiresItemId is int r && !questItems.Contains(r)) ModelState.AddModelError(nameof(form.RequiresItemId), "Unknown item.");
            if (!Enum.IsDefined(form.Type)) ModelState.AddModelError(nameof(form.Type), "Unknown zone type.");
            if (form.Type == ZoneType.Lock && string.IsNullOrWhiteSpace(form.Answer))
                ModelState.AddModelError(nameof(form.Answer), "A lock needs a code.");
            if (form.Type == ZoneType.Item && form.GivesItemId == null)
                ModelState.AddModelError(nameof(form.GivesItemId), "Choose the item this zone gives.");
            if (form.X + form.Width > 100.01 || form.Y + form.Height > 100.01)
                ModelState.AddModelError("", "The zone goes outside the image.");

            if (!ModelState.IsValid)
            {
                await SetItemsAsync(zone.Room.QuestId);
                ViewData["Room"] = zone.Room;
                return View(form);
            }

            zone.Name = form.Name.Trim();
            zone.Type = form.Type;
            zone.Text = form.Text?.Trim();
            zone.Answer = form.Type == ZoneType.Lock ? form.Answer!.Trim() : null;
            zone.GivesItemId = form.Type == ZoneType.Item ? form.GivesItemId : null;
            zone.RequiresItemId = form.RequiresItemId;
            zone.X = form.X;
            zone.Y = form.Y;
            zone.Width = form.Width;
            zone.Height = form.Height;
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { roomId = zone.RoomId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var zone = await db.Zones.FindAsync(id);
            if (zone == null) return NotFound();
            db.Zones.Remove(zone);
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { roomId = zone.RoomId });
        }

        private async Task SetItemsAsync(int questId) =>
            ViewData["Items"] = await db.Items.AsNoTracking().Where(i => i.QuestId == questId).OrderBy(i => i.Name).ToListAsync();
    }
}
