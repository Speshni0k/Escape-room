using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Studio.Controllers
{
    public class QuestsController(ApplicationDbContext db, IImageStorageService images, IQuestDeletionService questDeletion) : StudioController(db)
    {
        public async Task<IActionResult> Index()
        {
            var quests = await MyQuests.AsNoTracking().OrderByDescending(q => q.CreatedAt)
                .Select(q => new MyQuestCardViewModel(q.Id, q.Title, q.CoverImage, q.Rooms.Count, q.TimeLimitMinutes,
                    q.IsPublished, q.IsHidden, q.HiddenReason,
                    Db.Runs.Count(r => r.QuestId == q.Id && r.Status == RunStatus.Won && r.UserId != q.AuthorId),
                    Db.Ratings.Where(r => r.QuestId == q.Id).Average(r => (double?)r.Stars),
                    Db.Ratings.Count(r => r.QuestId == q.Id),
                    Db.Reports.Count(r => r.QuestId == q.Id)))
                .ToListAsync();
            return View(quests);
        }

        public IActionResult Create() => View(new QuestFormDto());

        [HttpPost]
        [EnableRateLimiting(RateLimits.Uploads)]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create(QuestFormDto form)
        {
            // A new quest has no rooms yet, so it cannot be published.
            form.IsPublished = false;
            if (!ModelState.IsValid) return View(form);

            var quest = new Quest { AuthorId = UserId, Title = form.Title.Trim(), CreatedAt = DateTime.UtcNow };
            Apply(form, quest);
            var (cover, coverError) = await SaveImageAsync(form.Cover, form.CoverUrl);
            if (coverError != null) { ModelState.AddModelError(nameof(form.CoverUrl), coverError); return View(form); }
            quest.CoverImage = cover;

            Db.Quests.Add(quest);
            await Db.SaveChangesAsync();
            return RedirectToAction(nameof(Edit), new { id = quest.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var quest = await LoadAsync(id);
            if (quest == null) return NotFound();
            SetLists(quest);
            return View(new QuestFormDto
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
        [EnableRateLimiting(RateLimits.Uploads)]
        [RequestSizeLimit(UploadLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Edit(int id, QuestFormDto form)
        {
            var quest = await LoadAsync(id);
            if (quest == null) return NotFound();
            form.Id = id;
            form.CurrentCover = quest.CoverImage;
            SetLists(quest);

            if (form.IsPublished)
                foreach (var problem in QuestValidator.PublishProblems(quest))
                    ModelState.AddModelError(nameof(form.IsPublished), problem);
            if (!ModelState.IsValid) return View(form);

            var (cover, coverError) = await SaveImageAsync(form.Cover, form.CoverUrl);
            if (coverError != null) { ModelState.AddModelError(nameof(form.CoverUrl), coverError); return View(form); }
            if (cover != null)
            {
                await images.DeleteAsync(quest.CoverImage);
                quest.CoverImage = cover;
            }

            quest.Title = form.Title.Trim();
            Apply(form, quest);
            await Db.SaveChangesAsync();
            TempData["Saved"] = "Quest saved.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, bool confirm)
        {
            if (!await MyQuests.AnyAsync(q => q.Id == id)) return NotFound();
            if (!confirm)
            {
                TempData["Error"] = "Tick the confirmation box to delete the quest.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            await questDeletion.DeleteQuestAsync(id);
            return RedirectToAction(nameof(Index));
        }

        private Task<Quest?> LoadAsync(int id) =>
            MyQuests
                .Include(q => q.Rooms.OrderBy(r => r.Order)).ThenInclude(r => r.Zones)
                .Include(q => q.Items.OrderBy(i => i.Name))
                .Include(q => q.Recipes).ThenInclude(r => r.ItemA)
                .Include(q => q.Recipes).ThenInclude(r => r.ItemB)
                .Include(q => q.Recipes).ThenInclude(r => r.ResultItem)
                .AsSplitQuery()
                .FirstOrDefaultAsync(q => q.Id == id);

        private void SetLists(Quest quest)
        {
            ViewData["Rooms"] = quest.Rooms;
            ViewData["Items"] = quest.Items;
            ViewData["Recipes"] = quest.Recipes;
            ViewData["Hidden"] = quest.IsHidden ? quest.HiddenReason ?? "Hidden by a moderator." : null;
        }

        private static void Apply(QuestFormDto form, Quest quest)
        {
            quest.Description = form.Description?.Trim();
            quest.TimeLimitMinutes = form.TimeLimitMinutes;
            quest.HintPenaltySeconds = form.HintPenaltySeconds;
            quest.IsPublished = form.IsPublished;
        }
    }
}
