using Escape_room.Security;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Data
{
    // Creates the Admin role and gives it to the account named in secrets.json ("Admin": { "Email": "..." }).
    // Nobody can make themselves admin through the site.
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
        {
            using var scope = services.CreateScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<IdentityRole>>();

            if (!await roles.RoleExistsAsync(Roles.Admin))
                await roles.CreateAsync(new IdentityRole(Roles.Admin));

            var email = config["Admin:Email"];
            if (string.IsNullOrWhiteSpace(email)) return;

            var user = await users.FindByEmailAsync(email);
            if (user == null)
            {
                // The address itself isn't logged: logs shouldn't hold personal data.
                logger.LogWarning("The Admin:Email account is not registered yet. Register it, then restart the site.");
                return;
            }

            if (!await users.IsInRoleAsync(user, Roles.Admin))
                await users.AddToRoleAsync(user, Roles.Admin);
        }
    }
}
