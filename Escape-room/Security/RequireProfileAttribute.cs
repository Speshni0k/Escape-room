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
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null)
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                if (!await db.Profiles.AnyAsync(p => p.UserId == userId))
                {
                    var request = context.HttpContext.Request;
                    var returnUrl = HttpMethods.IsGet(request.Method) ? request.Path + request.QueryString : "/";
                    context.Result = new RedirectToPageResult("/Account/Manage/Nickname", new { area = "Identity", returnUrl });
                    return;
                }
            }
            await next();
        }
    }
}
