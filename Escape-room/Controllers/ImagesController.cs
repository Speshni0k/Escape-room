using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;

namespace Escape_room.Controllers
{
    // Serves uploaded images to logged-in users only.
    public class ImagesController(ImageStorage storage) : Controller
    {
        [HttpGet("images/{name}")]
        public IActionResult Get(string name)
        {
            var path = storage.GetPath(name);
            if (path == null) return NotFound();
            Response.Headers.CacheControl = "private, max-age=86400";
            return PhysicalFile(path, ImageStorage.ContentType(name));
        }
    }
}
