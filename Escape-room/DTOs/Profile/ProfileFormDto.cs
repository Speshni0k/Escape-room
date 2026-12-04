using System.ComponentModel.DataAnnotations;

namespace Escape_room.DTOs.Profile
{
    public class ProfileFormDto
    {
        [Required, RegularExpression("^[A-Za-z0-9_-]{3,24}$", ErrorMessage = "Use 3 to 24 letters, digits, - or _.")]
        [Display(Name = "Nickname")]
        public string DisplayName { get; set; } = "";

        public string? ReturnUrl { get; set; }
    }
}
