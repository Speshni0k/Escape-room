using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Identity.Pages.Account
{
    public class ForgotPasswordInput
    {
        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = "";
    }
}
