using System.ComponentModel.DataAnnotations;
using Escape_room.Areas.Studio.Models;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Studio.Controllers
{
    // Zone editor without JavaScript: the scene is an <input type="image">, the first click
    // remembers a corner, the second click creates the rectangle.
    public class ZonesController(ApplicationDbContext db, ImageStorage images) : StudioController(db)
    {
        [HttpPost]
        [EnableRateLimiting(RateLimits.Uploads)]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> CloseUp(int id, IFormFile? file, [StringLength(RemoteImageFetcher.MaxUrlLength)] string? url)
        {
            var zone = await MyZones.FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            var (name, error) = ModelState.IsValid ? await SaveImageAsync(file, url) : (null, "The link is too long.");
            if (name == null && error == null) error = "Choose a picture or paste a link to one.";
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Edit), new { id });
            }
            await images.DeleteAsync(zone.CloseUpImage);
            zone.CloseUpImage = name;
            await Db.SaveChangesAsync();
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveCloseUp(int id)
        {
            var zone = await MyZones.FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            await images.DeleteAsync(zone.CloseUpImage);
            zone.CloseUpImage = null;
            await Db.SaveChangesAsync();
            return RedirectToAction(nameof(Edit), new { id });
        }

        private static string CornerKey(int roomId) => $"Corner{roomId}";

        public async Task<IActionResult> Index(int roomId)
        {
            var room = await MyRooms.AsNoTracking()
                .Include(r => r.Zones.OrderBy(z => z.Id)).ThenInclude(z => z.GivesItem)
                .Include(r => r.Zones).ThenInclude(z => z.RequiresItem)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Id == roomId);
            if (room == null) return NotFound();
            ViewData["Corner"] = TempData.Peek(CornerKey(roomId)) as string;
            return View(room);
        }

        [HttpPost]
        public async Task<IActionResult> Click(int roomId, [FromForm(Name = "scene.x")] int x, [FromForm(Name = "scene.y")] int y)
        {
            if (!await MyRooms.AnyAsync(r => r.Id == roomId)) return NotFound();
            x = Math.Clamp(x, 0, SceneGeometry.Width);
            y = Math.Clamp(y, 0, SceneGeometry.Height);

            if (TempData[CornerKey(roomId)] is not string corner)
            {
                TempData[CornerKey(roomId)] = $"{x},{y}";
                return RedirectToAction(nameof(Index), new { roomId });
            }

            // Remove explicitly: the redirect below would otherwise Keep() the value and the corner would stick forever.
            TempData.Remove(CornerKey(roomId));
            var parts = corner.Split(',');
            var (zx, zy, zw, zh) = SceneGeometry.RectFromCorners(int.Parse(parts[0]), int.Parse(parts[1]), x, y);
            if (zw < 0.5 || zh < 0.5)
            {
                TempData["Error"] = "The zone is too small. Click two opposite corners.";
                return RedirectToAction(nameof(Index), new { roomId });
            }

            var count = await Db.Zones.CountAsync(z => z.RoomId == roomId);
            var zone = new Zone { RoomId = roomId, Name = $"Zone {count + 1}", Type = ZoneType.Clue, X = zx, Y = zy, Width = zw, Height = zh };
            Db.Zones.Add(zone);
            await Db.SaveChangesAsync();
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
            var zone = await MyZones.Include(z => z.Room).FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            await SetViewDataAsync(zone.Room, zone.Id);
            return View(new ZoneForm
            {
                Id = zone.Id,
                RoomId = zone.RoomId,
                Name = zone.Name,
                Type = zone.Type,
                Text = zone.Text,
                SuccessText = zone.SuccessText,
                LockedText = zone.LockedText,
                Answer = zone.Answer,
                Options = zone.Options,
                StepOrder = zone.StepOrder,
                SwitchTarget = zone.SwitchTarget,
                GivesItemId = zone.GivesItemId,
                RequiresItemId = zone.RequiresItemId,
                ConsumesItem = zone.ConsumesItem,
                CompletesRoom = zone.CompletesRoom,
                X = Math.Round(zone.X, 2),
                Y = Math.Round(zone.Y, 2),
                Width = Math.Round(zone.Width, 2),
                Height = Math.Round(zone.Height, 2),
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, ZoneForm form)
        {
            var zone = await MyZones.Include(z => z.Room).FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            form.Id = id;
            form.RoomId = zone.RoomId;

            // Items must belong to the same quest; ids from the form are not trusted.
            var questItems = await Db.Items.Where(i => i.QuestId == zone.Room.QuestId).Select(i => i.Id).ToListAsync();
            if (form.GivesItemId is int g && !questItems.Contains(g)) ModelState.AddModelError(nameof(form.GivesItemId), "Unknown item.");
            if (form.RequiresItemId is int r && !questItems.Contains(r)) ModelState.AddModelError(nameof(form.RequiresItemId), "Unknown item.");
            if (!Enum.IsDefined(form.Type)) ModelState.AddModelError(nameof(form.Type), "Unknown zone type.");

            var candidate = new Zone
            {
                Name = form.Name.Trim(),
                Type = form.Type,
                Text = Clean(form.Text),
                SuccessText = Clean(form.SuccessText),
                LockedText = Clean(form.LockedText),
                Answer = form.Type is ZoneType.CodeLock or ZoneType.TextAnswer or ZoneType.Choice ? Clean(form.Answer) : null,
                Options = form.Type == ZoneType.Choice ? string.Join("\n", ZoneRules.SplitOptions(form.Options)) : null,
                StepOrder = form.Type == ZoneType.Step ? form.StepOrder : null,
                SwitchTarget = form.Type == ZoneType.Switch && form.SwitchTarget,
                GivesItemId = form.GivesItemId,
                RequiresItemId = form.RequiresItemId,
                ConsumesItem = form.RequiresItemId != null && form.ConsumesItem,
                CompletesRoom = GameEngine.IsPuzzle(form.Type) && form.CompletesRoom,
                X = form.X, Y = form.Y, Width = form.Width, Height = form.Height,
            };
            var others = await Db.Zones.AsNoTracking().Where(z => z.RoomId == zone.RoomId && z.Id != id).ToListAsync();
            foreach (var (field, message) in ZoneRules.Problems(candidate, others))
                ModelState.AddModelError(field, message);

            if (!ModelState.IsValid)
            {
                await SetViewDataAsync(zone.Room, zone.Id);
                return View(form);
            }

            zone.Name = candidate.Name;
            zone.Type = candidate.Type;
            zone.Text = candidate.Text;
            zone.SuccessText = candidate.SuccessText;
            zone.LockedText = candidate.LockedText;
            zone.Answer = candidate.Answer;
            zone.Options = candidate.Options;
            zone.StepOrder = candidate.StepOrder;
            zone.SwitchTarget = candidate.SwitchTarget;
            zone.GivesItemId = candidate.GivesItemId;
            zone.RequiresItemId = candidate.RequiresItemId;
            zone.ConsumesItem = candidate.ConsumesItem;
            zone.CompletesRoom = candidate.CompletesRoom;
            zone.X = candidate.X;
            zone.Y = candidate.Y;
            zone.Width = candidate.Width;
            zone.Height = candidate.Height;
            await Db.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { roomId = zone.RoomId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var zone = await MyZones.FirstOrDefaultAsync(z => z.Id == id);
            if (zone == null) return NotFound();
            Db.Zones.Remove(zone);
            await Db.SaveChangesAsync();
            await images.DeleteAsync(zone.CloseUpImage);
            return RedirectToAction(nameof(Index), new { roomId = zone.RoomId });
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private async Task SetViewDataAsync(Room room, int id)
        {
            ViewData["Room"] = room;
            ViewData["CloseUp"] = await Db.Zones.Where(z => z.Id == id).Select(z => z.CloseUpImage).FirstOrDefaultAsync();
            ViewData["Items"] = await Db.Items.AsNoTracking().Where(i => i.QuestId == room.QuestId).OrderBy(i => i.Name).ToListAsync();
        }
    }
}
