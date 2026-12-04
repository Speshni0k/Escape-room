using System.ComponentModel.DataAnnotations;

namespace Escape_room.DTOs.Account
{
    public class ForgotPasswordDto
    {
        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = "";
    }
}
