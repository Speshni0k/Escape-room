using System.Text.RegularExpressions;

namespace Escape_room.Services
{
    // Stores uploaded images outside wwwroot under random names.
    // The file type comes from the file's own bytes; the client's name and content type are ignored.
    public partial class ImageStorage(string directory)
    {
        public const long MaxBytes = 5 * 1024 * 1024;

        [GeneratedRegex("^[0-9a-f]{32}\\.(jpg|png|webp)$")]
        private static partial Regex SafeName();

        public static string? DetectExtension(ReadOnlySpan<byte> head)
        {
            if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) return "jpg";
            if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "png";
            if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8)) return "webp";
            return null;
        }

        // Returns the stored file name, or null with an error message for the user.
        public async Task<(string? Name, string? Error)> SaveAsync(IFormFile file)
        {
            if (file.Length == 0) return (null, "The file is empty.");
            if (file.Length > MaxBytes) return (null, "The image must be 5 MB or smaller.");

            await using var input = file.OpenReadStream();
            var head = new byte[12];
            var read = await input.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);
            var ext = DetectExtension(head.AsSpan(0, read));
            if (ext == null) return (null, "Only JPEG, PNG and WebP images are allowed.");

            Directory.CreateDirectory(directory);
            var name = $"{Guid.NewGuid():N}.{ext}";
            await using var output = File.Create(Path.Combine(directory, name));
            await output.WriteAsync(head.AsMemory(0, read));
            await input.CopyToAsync(output);
            return (name, null);
        }

        public string? GetPath(string? name)
        {
            if (name == null || !SafeName().IsMatch(name)) return null;
            var path = Path.Combine(directory, name);
            return File.Exists(path) ? path : null;
        }

        public void Delete(string? name)
        {
            var path = GetPath(name);
            if (path != null) File.Delete(path);
        }

        public static string ContentType(string name) => Path.GetExtension(name) switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg",
        };
    }
}
