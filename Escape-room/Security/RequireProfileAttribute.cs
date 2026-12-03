using System.Security.Claims;
using Escape_room.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Security
{
    // Sends players without a nickname to the nickname page first, so other players never see an email.
    public class RequireProfileAttribute : Attribute, IAsyncActionFilter
    {
        public const string NicknameKey = "Nickname";

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null)
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var nickname = await db.Profiles.Where(p => p.UserId == userId).Select(p => p.DisplayName).FirstOrDefaultAsync();
                if (nickname == null)
                {
                    var request = context.HttpContext.Request;
                    var returnUrl = HttpMethods.IsGet(request.Method) ? request.Path + request.QueryString : "/";
                    context.Result = new RedirectToPageResult("/Account/Manage/Nickname", new { area = "Identity", returnUrl });
                    return;
                }
                // The menu shows the nickname too; keeping it here saves the layout a second query.
                context.HttpContext.Items[NicknameKey] = nickname;
            }
            await next();
        }
    }
}
