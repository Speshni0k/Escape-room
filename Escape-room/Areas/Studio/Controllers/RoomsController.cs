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
    public class RoomsController(ApplicationDbContext db, ImageStorage images) : StudioController(db)
    {
        public async Task<IActionResult> Create(int questId)
        {
            if (!await MyQuests.AnyAsync(q => q.Id == questId)) return NotFound();
            await SetItemsAsync(questId);
            return View(new RoomForm { QuestId = questId });
        }

        [HttpPost]
        [EnableRateLimiting(RateLimits.Uploads)]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create(int questId, RoomForm form)
        {
            if (!await MyQuests.AnyAsync(q => q.Id == questId)) return NotFound();
            form.QuestId = questId;
            if (form.Image == null && string.IsNullOrWhiteSpace(form.ImageUrl))
                ModelState.AddModelError(nameof(form.Image), "Upload the scene image or paste a link to it.");
            await ValidateItemAsync(questId, form);
            if (!ModelState.IsValid) { await SetItemsAsync(questId); return View(form); }

            var (name, error) = await SaveImageAsync(form.Image, form.ImageUrl);
            if (error != null)
            {
                ModelState.AddModelError(nameof(form.ImageUrl), error);
                await SetItemsAsync(questId);
                return View(form);
            }

            // Rooms are played in ascending Order; gaps after deletes are fine.
            var order = (await Db.Rooms.Where(r => r.QuestId == questId).MaxAsync(r => (int?)r.Order) ?? 0) + 1;
            var room = new Room { QuestId = questId, Order = order, Title = form.Title.Trim(), Image = name! };
            Apply(form, room);
            Db.Rooms.Add(room);
            await Db.SaveChangesAsync();
            return RedirectToAction("Index", "Zones", new { roomId = room.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var room = await MyRooms.FirstOrDefaultAsync(r => r.Id == id);
            if (room == null) return NotFound();
            await SetItemsAsync(room.QuestId);
            return View(new RoomForm
            {
                Id = room.Id,
                QuestId = room.QuestId,
                Title = room.Title,
                Story = room.Story,
                Hint1 = room.Hint1,
                Hint2 = room.Hint2,
                MechanismText = room.MechanismText,
                MechanismGivesItemId = room.MechanismGivesItemId,
                MechanismCompletesRoom = room.MechanismCompletesRoom,
                CurrentImage = room.Image,
            });
        }

        [HttpPost]
        [EnableRateLimiting(RateLimits.Uploads)]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Edit(int id, RoomForm form)
        {
            var room = await MyRooms.FirstOrDefaultAsync(r => r.Id == id);
            if (room == null) return NotFound();
            form.Id = id;
            form.QuestId = room.QuestId;
            form.CurrentImage = room.Image;
            await ValidateItemAsync(room.QuestId, form);
            if (!ModelState.IsValid) { await SetItemsAsync(room.QuestId); return View(form); }

            var (name, error) = await SaveImageAsync(form.Image, form.ImageUrl);
            if (error != null)
            {
                ModelState.AddModelError(nameof(form.ImageUrl), error);
                await SetItemsAsync(room.QuestId);
                return View(form);
            }
            if (name != null)
            {
                await images.DeleteAsync(room.Image);
                room.Image = name;
            }

            room.Title = form.Title.Trim();
            Apply(form, room);
            await Db.SaveChangesAsync();
            return RedirectToAction("Edit", "Quests", new { id = room.QuestId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, bool confirm)
        {
            var room = await MyRooms.Include(r => r.Zones).FirstOrDefaultAsync(r => r.Id == id);
            if (room == null) return NotFound();
            if (!confirm) return RedirectToAction(nameof(Edit), new { id });

            var files = room.Zones.Select(z => z.CloseUpImage).Append(room.Image).ToList();
            Db.Rooms.Remove(room);
            await Db.SaveChangesAsync();
            await images.DeleteAsync(files);
            return RedirectToAction("Edit", "Quests", new { id = room.QuestId });
        }

        // Swaps the room with its neighbour. Players already inside the quest keep their room number,
        // so a run in progress may jump; acceptable for an editor action.
        [HttpPost]
        public async Task<IActionResult> Move(int id, bool up)
        {
            var room = await MyRooms.FirstOrDefaultAsync(r => r.Id == id);
            if (room == null) return NotFound();
            var neighbour = up
                ? await Db.Rooms.Where(r => r.QuestId == room.QuestId && r.Order < room.Order).OrderByDescending(r => r.Order).FirstOrDefaultAsync()
                : await Db.Rooms.Where(r => r.QuestId == room.QuestId && r.Order > room.Order).OrderBy(r => r.Order).FirstOrDefaultAsync();
            if (neighbour == null) return RedirectToAction("Edit", "Quests", new { id = room.QuestId });

            // (QuestId, Order) is unique, so park one room on a free number first.
            await using var tx = await Db.Database.BeginTransactionAsync();
            var (a, b) = (room.Order, neighbour.Order);
            room.Order = -1;
            await Db.SaveChangesAsync();
            neighbour.Order = a;
            await Db.SaveChangesAsync();
            room.Order = b;
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
            return RedirectToAction("Edit", "Quests", new { id = room.QuestId });
        }

        private async Task ValidateItemAsync(int questId, RoomForm form)
        {
            if (form.MechanismGivesItemId is int itemId && !await Db.Items.AnyAsync(i => i.Id == itemId && i.QuestId == questId))
                ModelState.AddModelError(nameof(form.MechanismGivesItemId), "Unknown item.");
        }

        private async Task SetItemsAsync(int questId) =>
            ViewData["Items"] = await Db.Items.AsNoTracking().Where(i => i.QuestId == questId).OrderBy(i => i.Name).ToListAsync();

        private static void Apply(RoomForm form, Room room)
        {
            room.Story = form.Story?.Trim();
            room.Hint1 = form.Hint1?.Trim();
            room.Hint2 = form.Hint2?.Trim();
            room.MechanismText = form.MechanismText?.Trim();
            room.MechanismGivesItemId = form.MechanismGivesItemId;
            room.MechanismCompletesRoom = form.MechanismCompletesRoom;
        }
    }
}
