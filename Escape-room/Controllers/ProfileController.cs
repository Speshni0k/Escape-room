using Escape_room.Data;
using Escape_room.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Controllers
{
    // Public player pages. The nickname itself is edited in Account > Nickname.
    public class ProfileController(ApplicationDbContext db) : Controller
    {
        [HttpGet("authors/{name}")]
        public async Task<IActionResult> Author(string name)
        {
            var normalized = name.ToUpperInvariant();
            var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.NormalizedName == normalized);
            if (profile == null) return NotFound();

            var quests = await db.Quests.AsNoTracking()
                .Where(q => q.AuthorId == profile.UserId && q.IsPublished && !q.IsHidden)
                .OrderByDescending(q => q.CreatedAt)
                .Select(q => new QuestCardViewModel(q.Id, q.Title, q.CoverImage, profile.DisplayName, q.Rooms.Count, q.TimeLimitMinutes,
                    db.Runs.Count(r => r.QuestId == q.Id && r.Status == RunStatus.Won && r.UserId != q.AuthorId),
                    db.Ratings.Where(r => r.QuestId == q.Id).Average(r => (double?)r.Stars),
                    db.Ratings.Count(r => r.QuestId == q.Id)))
                .ToListAsync();

            // Only escapes from quests everyone can see, so drafts and hidden quests don't leak through profiles.
            var wins = await db.Runs.AsNoTracking()
                .Where(r => r.UserId == profile.UserId && r.Status == RunStatus.Won && r.Quest.IsPublished && !r.Quest.IsHidden
                    && r.Quest.AuthorId != profile.UserId) // test runs of their own quests aren't escapes
                .Select(r => new { r.QuestId, r.Quest.Title, r.StartedAt, r.FinishedAt, r.HintsUsed, r.Quest.HintPenaltySeconds })
                .ToListAsync();
            var recent = wins.OrderByDescending(w => w.FinishedAt).Take(10)
                .Select(w => new EscapeRowViewModel(w.QuestId, w.Title,
                    w.FinishedAt!.Value - w.StartedAt + TimeSpan.FromSeconds(w.HintsUsed * w.HintPenaltySeconds), w.FinishedAt.Value))
                .ToList();

            return View(new ProfilePageViewModel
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
