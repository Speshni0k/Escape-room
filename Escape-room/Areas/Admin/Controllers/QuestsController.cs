using Escape_room.Areas.Admin.Models;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Admin.Controllers
{
    public class QuestsController(ApplicationDbContext db, ImageStorage images) : AdminController
    {
        public async Task<IActionResult> Index()
        {
            var quests = await db.Quests.AsNoTracking().Include(q => q.Rooms).OrderBy(q => q.Title).ToListAsync();
            return View(quests);
        }

        public IActionResult Create() => View(new QuestForm());

        [HttpPost]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create(QuestForm form)
        {
            // A new quest has no rooms yet, so it cannot be published.
            form.IsPublished = false;
            if (!ModelState.IsValid) return View(form);

            var quest = new Quest { Title = form.Title.Trim() };
            Apply(form, quest);
            if (form.Cover != null)
            {
                var (name, error) = await images.SaveAsync(form.Cover);
                if (error != null) { ModelState.AddModelError(nameof(form.Cover), error); return View(form); }
                quest.CoverImage = name;
            }

            db.Quests.Add(quest);
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Edit), new { id = quest.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var quest = await LoadAsync(id);
            if (quest == null) return NotFound();
            SetLists(quest);
            return View(new QuestForm
            {
                Id = quest.Id,
                Title = quest.Title,
                Description = quest.Description,
                TimeLimitMinutes = quest.TimeLimitMinutes,
                HintPenaltySeconds = quest.HintPenaltySeconds,
                IsPublished = quest.IsPublished,
                CurrentCover = quest.CoverImage,
            });
        }

        [HttpPost]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Edit(int id, QuestForm form)
        {
            var quest = await LoadAsync(id);
            if (quest == null) return NotFound();
            form.Id = id;
            form.CurrentCover = quest.CoverImage;
            SetLists(quest);

            if (form.IsPublished && quest.Rooms.Count == 0)
                ModelState.AddModelError(nameof(form.IsPublished), "Add at least one room before publishing.");
            if (!ModelState.IsValid) return View(form);

            if (form.Cover != null)
            {
                var (name, error) = await images.SaveAsync(form.Cover);
                if (error != null) { ModelState.AddModelError(nameof(form.Cover), error); return View(form); }
                images.Delete(quest.CoverImage);
                quest.CoverImage = name;
            }

            quest.Title = form.Title.Trim();
            Apply(form, quest);
            await db.SaveChangesAsync();
            TempData["Saved"] = "Quest saved.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, bool confirm)
        {
            var quest = await LoadAsync(id);
            if (quest == null) return NotFound();
            if (!confirm)
            {
                TempData["Error"] = "Tick the confirmation box to delete the quest.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            var files = quest.Rooms.Select(r => r.Image).Concat(quest.Items.Select(i => i.Image)).Append(quest.CoverImage).ToList();
            db.Quests.Remove(quest);
            await db.SaveChangesAsync();
            files.ForEach(images.Delete);
            return RedirectToAction(nameof(Index));
        }

        private Task<Quest?> LoadAsync(int id) =>
            db.Quests.Include(q => q.Rooms.OrderBy(r => r.Order)).Include(q => q.Items.OrderBy(i => i.Name))
                .FirstOrDefaultAsync(q => q.Id == id);

        private void SetLists(Quest quest)
        {
            ViewData["Rooms"] = quest.Rooms;
            ViewData["Items"] = quest.Items;
        }

        private static void Apply(QuestForm form, Quest quest)
        {
            quest.Description = form.Description?.Trim();
            quest.TimeLimitMinutes = form.TimeLimitMinutes;
            quest.HintPenaltySeconds = form.HintPenaltySeconds;
            quest.IsPublished = form.IsPublished;
        }
    }
}
