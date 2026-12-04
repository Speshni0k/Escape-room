using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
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
    public class ModerationController(ApplicationDbContext db, IQuestDeletionService questDeletion, UserManager<IdentityUser> users) : Controller
    {
        private const string BanReason = "Author banned.";

        public async Task<IActionResult> Index(bool all = false)
        {
            var query = db.Quests.AsNoTracking();
            if (!all) query = query.Where(q => db.Reports.Any(r => r.QuestId == q.Id));

            var rows = await query
                .OrderByDescending(q => db.Reports.Count(r => r.QuestId == q.Id)).ThenByDescending(q => q.CreatedAt)
                .Take(200)
                .Select(q => new ModerationRowViewModel(q.Id, q.Title, q.CoverImage,
                    db.Profiles.Where(p => p.UserId == q.AuthorId).Select(p => p.DisplayName).FirstOrDefault() ?? "(no nickname)",
                    q.AuthorId, q.IsPublished, q.IsHidden, q.HiddenReason, q.CreatedAt,
                    db.Reports.Count(r => r.QuestId == q.Id),
                    db.Reports.Where(r => r.QuestId == q.Id).OrderByDescending(r => r.CreatedAt).Take(5).Select(r => r.Reason).ToList()))
                .ToListAsync();
            ViewData["All"] = all;

            var bannedAfter = DateTimeOffset.UtcNow.AddYears(50);
            ViewData["Banned"] = await db.Users.AsNoTracking()
                .Where(u => u.LockoutEnd != null && u.LockoutEnd > bannedAfter)
                .Select(u => new BannedUserViewModel(u.Id,
                    db.Profiles.Where(p => p.UserId == u.Id).Select(p => p.DisplayName).FirstOrDefault() ?? "(no nickname)",
                    u.Email, db.Quests.Count(q => q.AuthorId == u.Id)))
                .ToListAsync();
            return View(rows);
        }

        [HttpPost]
        public async Task<IActionResult> Unban(string userId)
        {
            var user = await users.FindByIdAsync(userId);
            if (user == null) return NotFound();
            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
            // Bring back only the quests the ban hid, not ones hidden for their own reasons.
            await db.Quests.Where(q => q.AuthorId == userId && q.HiddenReason == BanReason)
                .ExecuteUpdateAsync(s => s.SetProperty(q => q.IsHidden, false).SetProperty(q => q.HiddenReason, (string?)null));
            return Back("Ban lifted.");
        }

        // Deletes a banned account with all its quests and their files. Only for banned accounts, so a
        // misclick can't wipe an active player.
        [HttpPost]
        public async Task<IActionResult> DeleteAccount(string userId, bool confirm)
        {
            if (!confirm) return Back("Tick the box to confirm deleting the account.");
            var user = await users.FindByIdAsync(userId);
            if (user == null) return NotFound();
            if (user.LockoutEnd == null || user.LockoutEnd < DateTimeOffset.UtcNow.AddYears(50) || await users.IsInRoleAsync(user, Roles.Admin))
                return Back("Only banned, non-admin accounts can be deleted here.");

            foreach (var questId in await db.Quests.Where(q => q.AuthorId == userId).Select(q => q.Id).ToListAsync())
                await questDeletion.DeleteQuestAsync(questId);
            await users.DeleteAsync(user);
            return Back("Account and all its quests deleted.");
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
            await questDeletion.DeleteQuestAsync(id);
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
                .ExecuteUpdateAsync(s => s.SetProperty(q => q.IsHidden, true).SetProperty(q => q.HiddenReason, BanReason));
            return Back("Author banned and all their quests hidden.");
        }

        private RedirectToActionResult Back(string message)
        {
            TempData["Saved"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
