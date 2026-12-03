using Escape_room.Areas.Admin.Models;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Admin.Controllers
{
    public class RoomsController(ApplicationDbContext db, ImageStorage images) : AdminController
    {
        public async Task<IActionResult> Create(int questId)
        {
            if (!await db.Quests.AnyAsync(q => q.Id == questId)) return NotFound();
            return View(new RoomForm { QuestId = questId });
        }

        [HttpPost]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create(int questId, RoomForm form)
        {
            if (!await db.Quests.AnyAsync(q => q.Id == questId)) return NotFound();
            form.QuestId = questId;
            if (form.Image == null) ModelState.AddModelError(nameof(form.Image), "Upload the scene image.");
            if (!ModelState.IsValid) return View(form);

            var (name, error) = await images.SaveAsync(form.Image!);
            if (error != null) { ModelState.AddModelError(nameof(form.Image), error); return View(form); }

            // Rooms are played in ascending Order; gaps after deletes are fine.
            var order = (await db.Rooms.Where(r => r.QuestId == questId).MaxAsync(r => (int?)r.Order) ?? 0) + 1;
            var room = new Room { QuestId = questId, Order = order, Title = form.Title.Trim(), Image = name! };
            Apply(form, room);
            db.Rooms.Add(room);
            await db.SaveChangesAsync();
            return RedirectToAction("Index", "Zones", new { roomId = room.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var room = await db.Rooms.FindAsync(id);
            if (room == null) return NotFound();
            return View(new RoomForm
            {
                Id = room.Id,
                QuestId = room.QuestId,
                Title = room.Title,
                Story = room.Story,
                Hint1 = room.Hint1,
                Hint2 = room.Hint2,
                CurrentImage = room.Image,
            });
        }

        [HttpPost]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Edit(int id, RoomForm form)
        {
            var room = await db.Rooms.FindAsync(id);
            if (room == null) return NotFound();
            form.Id = id;
            form.QuestId = room.QuestId;
            form.CurrentImage = room.Image;
            if (!ModelState.IsValid) return View(form);

            if (form.Image != null)
            {
                var (name, error) = await images.SaveAsync(form.Image);
                if (error != null) { ModelState.AddModelError(nameof(form.Image), error); return View(form); }
                images.Delete(room.Image);
                room.Image = name!;
            }

            room.Title = form.Title.Trim();
            Apply(form, room);
            await db.SaveChangesAsync();
            return RedirectToAction("Edit", "Quests", new { id = room.QuestId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, bool confirm)
        {
            var room = await db.Rooms.FindAsync(id);
            if (room == null) return NotFound();
            if (!confirm) return RedirectToAction(nameof(Edit), new { id });

            db.Rooms.Remove(room);
            await db.SaveChangesAsync();
            images.Delete(room.Image);
            return RedirectToAction("Edit", "Quests", new { id = room.QuestId });
        }

        private static void Apply(RoomForm form, Room room)
        {
            room.Story = form.Story?.Trim();
            room.Hint1 = form.Hint1?.Trim();
            room.Hint2 = form.Hint2?.Trim();
        }
    }
}
