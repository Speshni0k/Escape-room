using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Admin.Models
{
    public class ItemForm
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";

        public IFormFile? Image { get; set; }
    }
}
