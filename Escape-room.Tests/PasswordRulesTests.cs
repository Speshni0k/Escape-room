using System.Text.RegularExpressions;
using Escape_room.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Escape_room.Tests
{
    // The browser pattern on the register and reset forms must accept exactly what Identity accepts.
    public class PasswordRulesTests
    {
        [Theory]
        [InlineData("Good#pass1")]
        [InlineData("Пароль#123x")]
        [InlineData("Пароль#123Xy")]
        [InlineData("short1!")]
        [InlineData("alllower1!")]
        [InlineData("ALLUPPER1!")]
        [InlineData("NoDigits!!")]
        [InlineData("NoSymbol123")]
        [InlineData("Spaces ok 1")]
        public async Task PatternAgreesWithIdentity(string password)
        {
            var options = new IdentityOptions();
            options.Password.RequiredLength = PasswordRules.MinLength;
            var users = new UserManager<IdentityUser>(new NoStore(), Options.Create(options), null!, null!, null!, null!, null!, null!, null!);
            var identityOk = (await new PasswordValidator<IdentityUser>().ValidateAsync(users, new IdentityUser(), password)).Succeeded;

            var patternOk = Regex.IsMatch(password, $"^(?:{PasswordRules.Pattern})$");

            Assert.Equal(identityOk, patternOk);
        }

        private sealed class NoStore : IUserStore<IdentityUser>
        {
            public void Dispose() { }
            public Task<string> GetUserIdAsync(IdentityUser u, CancellationToken c) => Task.FromResult(u.Id);
            public Task<string?> GetUserNameAsync(IdentityUser u, CancellationToken c) => Task.FromResult(u.UserName);
            public Task SetUserNameAsync(IdentityUser u, string? n, CancellationToken c) => Task.CompletedTask;
            public Task<string?> GetNormalizedUserNameAsync(IdentityUser u, CancellationToken c) => Task.FromResult(u.NormalizedUserName);
            public Task SetNormalizedUserNameAsync(IdentityUser u, string? n, CancellationToken c) => Task.CompletedTask;
            public Task<IdentityResult> CreateAsync(IdentityUser u, CancellationToken c) => Task.FromResult(IdentityResult.Success);
            public Task<IdentityResult> UpdateAsync(IdentityUser u, CancellationToken c) => Task.FromResult(IdentityResult.Success);
            public Task<IdentityResult> DeleteAsync(IdentityUser u, CancellationToken c) => Task.FromResult(IdentityResult.Success);
            public Task<IdentityUser?> FindByIdAsync(string id, CancellationToken c) => Task.FromResult<IdentityUser?>(null);
            public Task<IdentityUser?> FindByNameAsync(string n, CancellationToken c) => Task.FromResult<IdentityUser?>(null);
        }
    }
}
