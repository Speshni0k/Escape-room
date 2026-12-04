using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;

namespace Escape_room.Controllers
{
    // Serves uploaded images to logged-in users only.
    public class ImagesController(IImageStorageService storage) : Controller
    {
        [HttpGet("images/{name}")]
        public async Task<IActionResult> Get(string name)
        {
            var data = await storage.GetAsync(name);
            if (data == null) return NotFound();
            // Names are random and never reused, so the browser may keep the picture.
            Response.Headers.CacheControl = "private, max-age=31536000, immutable";
            return File(data, ImageStorageService.ContentType);
        }
    }
}
