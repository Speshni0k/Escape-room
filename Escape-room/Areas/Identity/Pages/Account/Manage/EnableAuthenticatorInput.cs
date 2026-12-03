using System.ComponentModel.DataAnnotations;

namespace Escape_room.Areas.Identity.Pages.Account.Manage
{
    public class EnableAuthenticatorInput
    {
        [Required, StringLength(9, MinimumLength = 6)]
        [Display(Name = "Verification code")]
        public string Code { get; set; } = "";
    }
}
