using Escape_room.Areas.Admin.Models;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Admin.Controllers
{
    public class ItemsController(ApplicationDbContext db, ImageStorage images) : AdminController
    {
        [HttpPost]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create(int questId, ItemForm form)
        {
            if (!await db.Quests.AnyAsync(q => q.Id == questId)) return NotFound();
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Item name is required (up to 100 characters).";
                return RedirectToAction("Edit", "Quests", new { id = questId });
            }

            var item = new Item { QuestId = questId, Name = form.Name.Trim() };
            if (form.Image != null)
            {
                var (name, error) = await images.SaveAsync(form.Image);
                if (error != null)
                {
                    TempData["Error"] = error;
                    return RedirectToAction("Edit", "Quests", new { id = questId });
                }
                item.Image = name;
            }

            db.Items.Add(item);
            await db.SaveChangesAsync();
            return RedirectToAction("Edit", "Quests", new { id = questId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await db.Items.FindAsync(id);
            if (item == null) return NotFound();
            db.Items.Remove(item);
            await db.SaveChangesAsync();
            images.Delete(item.Image);
            return RedirectToAction("Edit", "Quests", new { id = item.QuestId });
        }
    }
}
