using System.Security.Claims;
using Escape_room.Data;
using Escape_room.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Escape_room.Controllers
{
    public class ProfileController(ApplicationDbContext db) : Controller
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Setup(string? returnUrl)
        {
            var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == UserId);
            return View(new ProfileForm { DisplayName = profile?.DisplayName ?? "", ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Setup(ProfileForm form)
        {
            var normalized = form.DisplayName.Trim().ToUpperInvariant();
            if (ModelState.IsValid && await db.Profiles.AnyAsync(p => p.NormalizedName == normalized && p.UserId != UserId))
                ModelState.AddModelError(nameof(form.DisplayName), "This nickname is taken.");
            if (!ModelState.IsValid) return View(form);

            var profile = await db.Profiles.FirstOrDefaultAsync(p => p.UserId == UserId);
            if (profile == null)
                db.Profiles.Add(new PlayerProfile { UserId = UserId, DisplayName = form.DisplayName.Trim(), NormalizedName = normalized });
            else
            {
                profile.DisplayName = form.DisplayName.Trim();
                profile.NormalizedName = normalized;
            }

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Someone took the name between the check and the save (unique index).
                ModelState.AddModelError(nameof(form.DisplayName), "This nickname is taken.");
                return View(form);
            }

            // Only local addresses, so the form cannot be used to send people to another site.
            return Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl) : RedirectToAction("Index", "Quests");
        }

        [HttpGet("authors/{name}")]
        public async Task<IActionResult> Author(string name)
        {
            var normalized = name.ToUpperInvariant();
            var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.NormalizedName == normalized);
            if (profile == null) return NotFound();

            var quests = await db.Quests.AsNoTracking()
                .Where(q => q.AuthorId == profile.UserId && q.IsPublished && !q.IsHidden)
                .OrderByDescending(q => q.CreatedAt)
                .Select(q => new QuestCard(q.Id, q.Title, q.CoverImage, profile.DisplayName, q.Rooms.Count, q.TimeLimitMinutes,
                    db.Runs.Count(r => r.QuestId == q.Id && r.Status == RunStatus.Won)))
                .ToListAsync();
            ViewData["Author"] = profile.DisplayName;
            return View(quests);
        }
    }
}
