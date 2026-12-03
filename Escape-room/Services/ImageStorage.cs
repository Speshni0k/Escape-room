using System.Text.RegularExpressions;
using SkiaSharp;

namespace Escape_room.Services
{
    // Stores uploaded images outside wwwroot under random names.
    // The file type comes from the file's own bytes; the client's name and content type are ignored.
    public partial class ImageStorage(string directory)
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        private const int MaxWidth = 1920;
        private const long MaxPixels = 40_000_000; // refuses "decompression bombs" before decoding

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

            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer);
            var bytes = buffer.ToArray();
            if (DetectExtension(bytes) == null) return (null, "Only JPEG, PNG and WebP images are allowed.");

            var webp = ReEncode(bytes);
            if (webp == null) return (null, "This image could not be read. Try saving it again as PNG or JPEG.");

            Directory.CreateDirectory(directory);
            var name = $"{Guid.NewGuid():N}.webp";
            await File.WriteAllBytesAsync(Path.Combine(directory, name), webp);
            return (name, null);
        }

        // Decodes and re-encodes the picture as WebP. This drops EXIF (GPS location, camera data) and anything
        // hidden in the file, and shrinks very large images. Phone photos are turned upright first, because
        // the EXIF orientation that told viewers how to rotate them is dropped too.
        public static byte[]? ReEncode(byte[] bytes)
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (codec == null) return null;
            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > MaxPixels) return null;

            using var raw = SKBitmap.Decode(codec);
            if (raw == null) return null;
            using var upright = codec.EncodedOrigin == SKEncodedOrigin.TopLeft ? null : Orient(raw, codec.EncodedOrigin);
            var decoded = upright ?? raw;

            var bitmap = decoded;
            SKBitmap? resized = null;
            if (decoded.Width > MaxWidth)
            {
                var height = (int)Math.Round(decoded.Height * (double)MaxWidth / decoded.Width);
                resized = decoded.Resize(new SKImageInfo(MaxWidth, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                if (resized == null) return null;
                bitmap = resized;
            }

            using (resized)
            using (var image = SKImage.FromBitmap(bitmap))
            using (var encoded = image.Encode(SKEncodedImageFormat.Webp, 85))
            {
                return encoded?.ToArray();
            }
        }

        // Applies an EXIF orientation so the picture looks the way the camera meant it.
        public static SKBitmap Orient(SKBitmap src, SKEncodedOrigin origin)
        {
            var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
            var dst = new SKBitmap(swap ? src.Height : src.Width, swap ? src.Width : src.Height);
            using var canvas = new SKCanvas(dst);
            switch (origin)
            {
                case SKEncodedOrigin.TopRight: canvas.Translate(dst.Width, 0); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.BottomRight: canvas.Translate(dst.Width, dst.Height); canvas.RotateDegrees(180); break;
                case SKEncodedOrigin.BottomLeft: canvas.Translate(0, dst.Height); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.LeftTop: canvas.Scale(-1, 1); canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.RightTop: canvas.Translate(dst.Width, 0); canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.RightBottom: canvas.Translate(dst.Width, dst.Height); canvas.Scale(1, -1); canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.LeftBottom: canvas.Translate(0, dst.Height); canvas.RotateDegrees(270); break;
            }
            using var image = SKImage.FromBitmap(src);
            canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
            return dst;
        }

        public string? GetPath(string? name)
        {
            if (name == null || !SafeName().IsMatch(name)) return null;
            var path = Path.Combine(directory, name);
            return File.Exists(path) ? path : null;
        }

        // Removes files no row points to (e.g. after an account and its quests were deleted).
        // Files younger than an hour are kept so an upload that is still being saved is not lost.
        public int DeleteUnreferenced(IReadOnlySet<string> referenced)
        {
            if (!Directory.Exists(directory)) return 0;
            var removed = 0;
            foreach (var path in Directory.EnumerateFiles(directory))
            {
                var name = Path.GetFileName(path);
                if (referenced.Contains(name) || File.GetLastWriteTimeUtc(path) > DateTime.UtcNow.AddHours(-1)) continue;
                File.Delete(path);
                removed++;
            }
            return removed;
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
