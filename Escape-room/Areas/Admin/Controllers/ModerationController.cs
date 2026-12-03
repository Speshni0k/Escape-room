using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Escape_room.Areas.Admin.Models;
using Escape_room.Data;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Areas.Admin.Controllers
{
    // Moderators review reports, hide or delete quests and ban authors who post junk.
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public class ModerationController(ApplicationDbContext db, QuestRemover remover, UserManager<IdentityUser> users) : Controller
    {
        public async Task<IActionResult> Index(bool all = false)
        {
            var query = db.Quests.AsNoTracking();
            if (!all) query = query.Where(q => db.Reports.Any(r => r.QuestId == q.Id));

            var rows = await query
                .OrderByDescending(q => db.Reports.Count(r => r.QuestId == q.Id)).ThenByDescending(q => q.CreatedAt)
                .Take(200)
                .Select(q => new ModerationRow(q.Id, q.Title,
                    db.Profiles.Where(p => p.UserId == q.AuthorId).Select(p => p.DisplayName).FirstOrDefault() ?? "(no nickname)",
                    q.AuthorId, q.IsPublished, q.IsHidden, q.HiddenReason, q.CreatedAt,
                    db.Reports.Count(r => r.QuestId == q.Id),
                    db.Reports.Where(r => r.QuestId == q.Id).OrderByDescending(r => r.CreatedAt).Take(5).Select(r => r.Reason).ToList()))
                .ToListAsync();
            ViewData["All"] = all;
            return View(rows);
        }

        [HttpPost]
        public async Task<IActionResult> Hide(int id, [StringLength(500)] string? reason)
        {
            var quest = await db.Quests.FindAsync(id);
            if (quest == null) return NotFound();
            quest.IsHidden = true;
            quest.HiddenReason = string.IsNullOrWhiteSpace(reason) || !ModelState.IsValid ? "Breaks the site rules." : reason.Trim();
            await db.SaveChangesAsync();
            return Back($"\"{quest.Title}\" is hidden.");
        }

        [HttpPost]
        public async Task<IActionResult> Unhide(int id)
        {
            var quest = await db.Quests.FindAsync(id);
            if (quest == null) return NotFound();
            quest.IsHidden = false;
            quest.HiddenReason = null;
            await db.SaveChangesAsync();
            return Back($"\"{quest.Title}\" is visible again.");
        }

        [HttpPost]
        public async Task<IActionResult> DismissReports(int id)
        {
            await db.Reports.Where(r => r.QuestId == id).ExecuteDeleteAsync();
            return Back("Reports dismissed.");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, bool confirm)
        {
            if (!confirm) return Back("Tick the box to confirm deleting.");
            await remover.RemoveAsync(id);
            return Back("Quest deleted.");
        }

        // Locks the account for good, signs it out within minutes and hides all its quests.
        [HttpPost]
        public async Task<IActionResult> Ban(string userId, bool confirm)
        {
            if (!confirm) return Back("Tick the box to confirm the ban.");
            var user = await users.FindByIdAsync(userId);
            if (user == null) return NotFound();
            if (user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier) || await users.IsInRoleAsync(user, Roles.Admin))
                return Back("Admins can't be banned here.");

            await users.SetLockoutEnabledAsync(user, true);
            await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await users.UpdateSecurityStampAsync(user);
            await db.Quests.Where(q => q.AuthorId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(q => q.IsHidden, true).SetProperty(q => q.HiddenReason, "Author banned."));
            return Back("Author banned and all their quests hidden.");
        }

        private RedirectToActionResult Back(string message)
        {
            TempData["Saved"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
