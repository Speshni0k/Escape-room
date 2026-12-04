using System.Security.Claims;
using Escape_room.Data;
using Escape_room.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Escape_room.Areas.Identity.Pages.Account.Manage
{
    // Account > Nickname: the public name other players see instead of the email.
    public class NicknameModel(ApplicationDbContext db) : PageModel
    {
        [BindProperty]
        public ProfileFormDto Input { get; set; } = new();

        public bool IsFirstTime { get; private set; }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task OnGetAsync(string? returnUrl)
        {
            var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == UserId);
            IsFirstTime = profile == null;
            Input = new ProfileFormDto { DisplayName = profile?.DisplayName ?? "", ReturnUrl = returnUrl };
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var name = Input.DisplayName.Trim();
            var normalized = name.ToUpperInvariant();
            if (ModelState.IsValid && await db.Profiles.AnyAsync(p => p.NormalizedName == normalized && p.UserId != UserId))
                ModelState.AddModelError("Input.DisplayName", "This nickname is taken.");
            if (!ModelState.IsValid) return Page();

            var profile = await db.Profiles.FirstOrDefaultAsync(p => p.UserId == UserId);
            if (profile == null)
                db.Profiles.Add(new PlayerProfile { UserId = UserId, DisplayName = name, NormalizedName = normalized });
            else
            {
                profile.DisplayName = name;
                profile.NormalizedName = normalized;
            }

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Someone took the name between the check and the save (unique index).
                ModelState.AddModelError("Input.DisplayName", "This nickname is taken.");
                return Page();
            }

            // Only local addresses, so the form cannot be used to send people to another site.
            if (Url.IsLocalUrl(Input.ReturnUrl)) return LocalRedirect(Input.ReturnUrl);
            TempData["StatusMessage"] = "Your nickname has been saved.";
            return RedirectToPage();
        }
    }
}
