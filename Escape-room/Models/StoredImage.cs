using System.ComponentModel.DataAnnotations;

namespace Escape_room.Models
{
    // An uploaded picture, already re-encoded to WebP. Kept in the database so it survives redeploys
    // on hosts whose disk is wiped (Render, Railway, containers).
    // shortcut: images live in Postgres (Supabase free tier = 500 MB, ~2000 pictures); move to object storage if that fills up.
    public class StoredImage
    {
        [Key, MaxLength(100)] public required string Name { get; set; }
        public required byte[] Data { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
