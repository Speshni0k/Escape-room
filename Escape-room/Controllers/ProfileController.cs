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
                    db.Runs.Count(r => r.QuestId == q.Id && r.Status == RunStatus.Won),
                    db.Ratings.Where(r => r.QuestId == q.Id).Average(r => (double?)r.Stars),
                    db.Ratings.Count(r => r.QuestId == q.Id)))
                .ToListAsync();

            // Only escapes from quests everyone can see, so drafts and hidden quests don't leak through profiles.
            var wins = await db.Runs.AsNoTracking()
                .Where(r => r.UserId == profile.UserId && r.Status == RunStatus.Won && r.Quest.IsPublished && !r.Quest.IsHidden)
                .Select(r => new { r.QuestId, r.Quest.Title, r.StartedAt, r.FinishedAt, r.HintsUsed, r.Quest.HintPenaltySeconds })
                .ToListAsync();
            var recent = wins.OrderByDescending(w => w.FinishedAt).Take(10)
                .Select(w => new EscapeRow(w.QuestId, w.Title,
                    w.FinishedAt!.Value - w.StartedAt + TimeSpan.FromSeconds(w.HintsUsed * w.HintPenaltySeconds), w.FinishedAt.Value))
                .ToList();

            return View(new ProfilePageModel
            {
                Name = profile.DisplayName,
                Quests = quests,
                Escapes = wins.Count,
                QuestsEscaped = wins.Select(w => w.QuestId).Distinct().Count(),
                RecentEscapes = recent,
            });
        }
    }
}
