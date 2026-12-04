using System.Text.RegularExpressions;
using Escape_room.Data;
using Escape_room.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace Escape_room.Services
{
    // Checks, cleans and stores uploaded pictures under random names.
    // The file type comes from the file's own bytes; the client's name and content type are ignored.
    public partial class ImageStorageService(ApplicationDbContext db) : IImageStorageService
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        public const string ContentType = "image/webp";
        private const int MaxWidth = 1920;
        private const long MaxPixels = 40_000_000; // refuses "decompression bombs" before decoding

        [GeneratedRegex("^[0-9a-f]{32}\\.webp$")]
        private static partial Regex SafeName();

        public static bool IsSafeName(string? name) => name != null && SafeName().IsMatch(name);

        public static string? DetectExtension(ReadOnlySpan<byte> head)
        {
            if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) return "jpg";
            if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "png";
            if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8)) return "webp";
            return null;
        }

        // Validates and re-encodes an upload. Returns WebP bytes, or null with an error message for the user.
        public static async Task<(byte[]? Webp, string? Error)> PrepareAsync(IFormFile file)
        {
            if (file.Length == 0) return (null, "The file is empty.");
            if (file.Length > MaxBytes) return (null, "The image must be 5 MB or smaller.");

            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer);
            return Prepare(buffer.ToArray());
        }

        public static (byte[]? Webp, string? Error) Prepare(byte[] bytes)
        {
            if (bytes.Length == 0) return (null, "The file is empty.");
            if (bytes.Length > MaxBytes) return (null, "The image must be 5 MB or smaller.");
            if (DetectExtension(bytes) == null) return (null, "Only JPEG, PNG and WebP images are allowed.");

            var webp = ReEncode(bytes);
            return webp == null ? (null, "This image could not be read. Try saving it again as PNG or JPEG.") : (webp, null);
        }

        // Returns the stored name, or null with an error message for the user.
        public async Task<(string? Name, string? Error)> SaveAsync(IFormFile file)
        {
            var (webp, error) = await PrepareAsync(file);
            return webp == null ? (null, error) : (await StoreAsync(webp), null);
        }

        // For pictures downloaded from a link: same checks as an upload.
        public async Task<(string? Name, string? Error)> SaveAsync(byte[] raw)
        {
            var (webp, error) = Prepare(raw);
            return webp == null ? (null, error) : (await StoreAsync(webp), null);
        }

        private async Task<string> StoreAsync(byte[] webp)
        {

            var name = $"{Guid.NewGuid():N}.webp";
            db.Images.Add(new StoredImage { Name = name, Data = webp, CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
            return name;
        }

        public async Task<byte[]?> GetAsync(string? name) =>
            IsSafeName(name) ? await db.Images.AsNoTracking().Where(i => i.Name == name).Select(i => i.Data).FirstOrDefaultAsync() : null;

        public Task DeleteAsync(string? name) => DeleteAsync([name]);

        public async Task DeleteAsync(IEnumerable<string?> names)
        {
            var list = names.Where(IsSafeName).Select(n => n!).ToList();
            if (list.Count > 0) await db.Images.Where(i => list.Contains(i.Name)).ExecuteDeleteAsync();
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
    }
}
