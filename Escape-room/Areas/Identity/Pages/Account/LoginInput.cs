using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Identity.Pages.Account
{
    public class LoginInput
    {
        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), MaxLength(256)]
        public string Password { get; set; } = "";

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }
}
