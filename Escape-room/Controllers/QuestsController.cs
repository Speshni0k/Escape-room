using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Controllers
{
    public class QuestsController(ApplicationDbContext db) : Controller
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index(string? q)
        {
            var query = db.Quests.AsNoTracking().Where(x => x.IsPublished && !x.IsHidden);
            var term = q?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                term = term.Length > 100 ? term[..100] : term;
                var lower = term.ToLower();
                query = query.Where(x => x.Title.ToLower().Contains(lower));
            }

            var cards = await query.OrderByDescending(x => x.CreatedAt).Take(60)
                .Select(x => new QuestCard(x.Id, x.Title, x.CoverImage,
                    db.Profiles.Where(p => p.UserId == x.AuthorId).Select(p => p.DisplayName).FirstOrDefault() ?? "player",
                    x.Rooms.Count, x.TimeLimitMinutes,
                    db.Runs.Count(r => r.QuestId == x.Id && r.Status == RunStatus.Won)))
                .ToListAsync();
            ViewData["Search"] = term;
            return View(cards);
        }

        public async Task<IActionResult> Details(int id)
        {
            var quest = await db.Quests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (quest == null || !QuestAccess.CanSee(quest, UserId, User.IsInRole(Roles.Admin))) return NotFound();

            var active = await db.Runs.AsNoTracking()
                .Where(r => r.QuestId == id && r.UserId == UserId && r.Status == RunStatus.InProgress)
                .Select(r => (int?)r.Id).FirstOrDefaultAsync();

            return View(new QuestDetailsModel
            {
                Quest = quest,
                Author = await db.Profiles.Where(p => p.UserId == quest.AuthorId).Select(p => p.DisplayName).FirstOrDefaultAsync() ?? "player",
                Rooms = await db.Rooms.CountAsync(r => r.QuestId == id),
                Leaderboard = (await Leaderboard.ForQuestAsync(db, quest)).Take(10).ToList(),
                ActiveRunId = active,
                IsAuthor = quest.AuthorId == UserId,
                AlreadyReported = await db.Reports.AnyAsync(r => r.QuestId == id && r.ReporterId == UserId),
            });
        }

        [HttpPost]
        [RequireProfile]
        public async Task<IActionResult> Start(int id)
        {
            var quest = await db.Quests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (quest == null || !QuestAccess.CanSee(quest, UserId, User.IsInRole(Roles.Admin))) return NotFound();

            var firstRoom = await db.Rooms.Where(r => r.QuestId == id).MinAsync(r => (int?)r.Order);
            if (firstRoom == null)
            {
                TempData["Error"] = "This quest has no rooms yet.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // One unfinished run per quest: continue it instead of starting over (the clock keeps running).
            var active = await db.Runs.FirstOrDefaultAsync(r => r.QuestId == id && r.UserId == UserId && r.Status == RunStatus.InProgress);
            if (active != null)
            {
                if (!GameEngine.ExpireIfLate(active, quest, DateTime.UtcNow))
                    return RedirectToAction("Index", "Play", new { runId = active.Id });
                await db.SaveChangesAsync();
            }

            var run = new Run { UserId = UserId, QuestId = id, StartedAt = DateTime.UtcNow, Status = RunStatus.InProgress, CurrentRoomOrder = firstRoom.Value };
            db.Runs.Add(run);
            await db.SaveChangesAsync();
            return RedirectToAction("Index", "Play", new { runId = run.Id });
        }

        [HttpPost]
        [RequireProfile]
        public async Task<IActionResult> Report(int id, [StringLength(500)] string? reason)
        {
            var quest = await db.Quests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (quest == null || !QuestAccess.CanSee(quest, UserId, User.IsInRole(Roles.Admin))) return NotFound();

            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason) || !ModelState.IsValid)
                TempData["Error"] = "Describe the problem in up to 500 characters.";
            else if (quest.AuthorId == UserId)
                TempData["Error"] = "You can't report your own quest.";
            else if (!await db.Reports.AnyAsync(r => r.QuestId == id && r.ReporterId == UserId))
            {
                db.Reports.Add(new QuestReport { QuestId = id, ReporterId = UserId, Reason = reason, CreatedAt = DateTime.UtcNow });
                await db.SaveChangesAsync();
                TempData["Saved"] = "Thanks, a moderator will take a look.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
