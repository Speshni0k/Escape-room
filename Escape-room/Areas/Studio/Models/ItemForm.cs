using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Studio.Models
{
    public class ItemForm
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";

        public IFormFile? Image { get; set; }
    }
}
