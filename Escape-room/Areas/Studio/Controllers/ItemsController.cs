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
    public class ItemsController(ApplicationDbContext db, ImageStorage images) : StudioController(db)
    {
        [HttpPost]
        [EnableRateLimiting(RateLimits.Uploads)]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create(int questId, ItemForm form)
        {
            if (!await MyQuests.AnyAsync(q => q.Id == questId)) return NotFound();
            if (!ModelState.IsValid) return BackWithError(questId, "Item name is required (up to 100 characters).");

            var item = new Item { QuestId = questId, Name = form.Name.Trim() };
            if (form.Image != null)
            {
                var (name, error) = await images.SaveAsync(form.Image);
                if (error != null) return BackWithError(questId, error);
                item.Image = name;
            }

            Db.Items.Add(item);
            await Db.SaveChangesAsync();
            return RedirectToAction("Edit", "Quests", new { id = questId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await MyItems.FirstOrDefaultAsync(i => i.Id == id);
            if (item == null) return NotFound();
            Db.Items.Remove(item);
            await Db.SaveChangesAsync();
            images.Delete(item.Image);
            return RedirectToAction("Edit", "Quests", new { id = item.QuestId });
        }

        [HttpPost]
        public async Task<IActionResult> AddRecipe(int questId, RecipeForm form)
        {
            if (!await MyQuests.AnyAsync(q => q.Id == questId)) return NotFound();

            // All three items must belong to this quest; ids from the form are not trusted.
            var ids = new[] { form.ItemAId, form.ItemBId, form.ResultItemId };
            var owned = await Db.Items.CountAsync(i => i.QuestId == questId && ids.Contains(i.Id));
            if (owned != ids.Distinct().Count()) return BackWithError(questId, "Choose items from this quest.");
            if (form.ItemAId == form.ItemBId) return BackWithError(questId, "Pick two different items to combine.");
            if (form.ResultItemId == form.ItemAId || form.ResultItemId == form.ItemBId)
                return BackWithError(questId, "The result must be a new item.");
            var exists = await Db.Recipes.AnyAsync(r => r.QuestId == questId &&
                ((r.ItemAId == form.ItemAId && r.ItemBId == form.ItemBId) || (r.ItemAId == form.ItemBId && r.ItemBId == form.ItemAId)));
            if (exists) return BackWithError(questId, "These two items already combine into something.");

            Db.Recipes.Add(new ItemRecipe { QuestId = questId, ItemAId = form.ItemAId, ItemBId = form.ItemBId, ResultItemId = form.ResultItemId });
            await Db.SaveChangesAsync();
            return RedirectToAction("Edit", "Quests", new { id = questId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRecipe(int id)
        {
            var recipe = await Db.Recipes.FirstOrDefaultAsync(r => r.Id == id && r.Quest.AuthorId == UserId);
            if (recipe == null) return NotFound();
            Db.Recipes.Remove(recipe);
            await Db.SaveChangesAsync();
            return RedirectToAction("Edit", "Quests", new { id = recipe.QuestId });
        }

        private RedirectToActionResult BackWithError(int questId, string error)
        {
            TempData["Error"] = error;
            return RedirectToAction("Edit", "Quests", new { id = questId });
        }
    }
}
