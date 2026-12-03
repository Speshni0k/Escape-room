using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Models
{
    // Public nickname, so emails are never shown to other players.
    public class PlayerProfile
    {
        [Key, MaxLength(450)] public required string UserId { get; set; }
        public IdentityUser User { get; set; } = null!;
        [MaxLength(24)] public required string DisplayName { get; set; }
        [MaxLength(24)] public required string NormalizedName { get; set; }
    }
}
