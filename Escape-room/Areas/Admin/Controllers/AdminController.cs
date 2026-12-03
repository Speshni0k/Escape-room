using Escape_room.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Escape_room.Areas.Admin.Controllers
{
    // Base for every admin controller: only the Admin role gets in.
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public abstract class AdminController : Controller
    {
        protected const long UploadLimit = 6 * 1024 * 1024;
    }
}
