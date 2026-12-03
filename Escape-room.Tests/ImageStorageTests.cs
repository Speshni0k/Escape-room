using System.Text;
using Escape_room.Services;
using Microsoft.AspNetCore.Http;
using SkiaSharp;

namespace Escape_room.Tests
{
    public class ImageStorageTests : IDisposable
    {
        private readonly string dir = Path.Combine(Path.GetTempPath(), "er-tests-" + Guid.NewGuid().ToString("N"));
        private ImageStorage Storage => new(dir);

        private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
        private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];
        private static readonly byte[] Webp = Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBPVP8 ");

        private static IFormFile File(byte[] bytes, string name) =>
            new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Image", name);

        [Fact]
        public void DetectsRealImageTypes()
        {
            Assert.Equal("png", ImageStorage.DetectExtension(Png));
            Assert.Equal("jpg", ImageStorage.DetectExtension(Jpg));
            Assert.Equal("webp", ImageStorage.DetectExtension(Webp));
        }

        [Fact]
        public void RejectsNonImages()
        {
            Assert.Null(ImageStorage.DetectExtension("MZ executable"u8));
            Assert.Null(ImageStorage.DetectExtension("<svg onload=x>"u8));
            Assert.Null(ImageStorage.DetectExtension([]));
        }

        private static byte[] RealPng(int width, int height)
        {
            using var bitmap = new SKBitmap(width, height);
            bitmap.Erase(SKColors.SaddleBrown);
            using var image = SKImage.FromBitmap(bitmap);
            return image.Encode(SKEncodedImageFormat.Png, 100).ToArray();
        }

        [Fact]
        public async Task SavesReEncodedWebpUnderRandomNameIgnoringClientName()
        {
            var (name, error) = await Storage.SaveAsync(File(RealPng(64, 36), "../../evil.exe"));
            Assert.Null(error);
            Assert.Matches("^[0-9a-f]{32}\\.webp$", name);
            var saved = System.IO.File.ReadAllBytes(Storage.GetPath(name)!);
            Assert.Equal("webp", ImageStorage.DetectExtension(saved));
        }

        // 3x2 picture with a red pixel in the top-left corner; everything else blue.
        private static SKBitmap Marked()
        {
            var b = new SKBitmap(3, 2);
            b.Erase(SKColors.Blue);
            b.SetPixel(0, 0, SKColors.Red);
            return b;
        }

        [Theory]
        [InlineData(SKEncodedOrigin.TopRight, 3, 2, 2, 0)]     // mirrored: red goes top-right
        [InlineData(SKEncodedOrigin.BottomRight, 3, 2, 2, 1)]  // upside down: bottom-right
        [InlineData(SKEncodedOrigin.BottomLeft, 3, 2, 0, 1)]   // flipped: bottom-left
        [InlineData(SKEncodedOrigin.LeftTop, 2, 3, 0, 0)]      // transposed: stays top-left
        [InlineData(SKEncodedOrigin.RightTop, 2, 3, 1, 0)]     // turned clockwise: top-right
        [InlineData(SKEncodedOrigin.RightBottom, 2, 3, 1, 2)]  // transverse: bottom-right
        [InlineData(SKEncodedOrigin.LeftBottom, 2, 3, 0, 2)]   // turned counter-clockwise: bottom-left
        public void OrientMovesPixelsLikeTheCameraMeant(SKEncodedOrigin origin, int w, int h, int redX, int redY)
        {
            using var src = Marked();
            using var dst = ImageStorage.Orient(src, origin);
            Assert.Equal((w, h), (dst.Width, dst.Height));
            Assert.Equal(SKColors.Red, dst.GetPixel(redX, redY));
            Assert.Equal(1, Enumerable.Range(0, w * h).Count(i => dst.GetPixel(i % w, i / w) == SKColors.Red));
        }

        [Fact]
        public void ShrinksHugeImages()
        {
            var webp = ImageStorage.ReEncode(RealPng(3000, 1000))!;
            using var bitmap = SKBitmap.Decode(webp);
            Assert.Equal(1920, bitmap.Width);
            Assert.Equal(640, bitmap.Height);
        }

        [Fact]
        public async Task RejectsBrokenFileWithImageHeader()
        {
            var (name, error) = await Storage.SaveAsync(File(Png, "fake.png"));
            Assert.Null(name);
            Assert.NotNull(error);
        }

        [Fact]
        public void DeletesOnlyOldUnreferencedFiles()
        {
            Directory.CreateDirectory(dir);
            var keep = Path.Combine(dir, "a.webp");
            var orphan = Path.Combine(dir, "b.webp");
            var fresh = Path.Combine(dir, "c.webp");
            foreach (var f in new[] { keep, orphan, fresh }) System.IO.File.WriteAllText(f, "x");
            System.IO.File.SetLastWriteTimeUtc(keep, DateTime.UtcNow.AddDays(-1));
            System.IO.File.SetLastWriteTimeUtc(orphan, DateTime.UtcNow.AddDays(-1));

            Assert.Equal(1, Storage.DeleteUnreferenced(new HashSet<string> { "a.webp" }));
            Assert.True(System.IO.File.Exists(keep));
            Assert.False(System.IO.File.Exists(orphan));
            Assert.True(System.IO.File.Exists(fresh));
        }

        [Fact]
        public async Task RejectsHtmlRenamedToJpg()
        {
            var (name, error) = await Storage.SaveAsync(File("<script>alert(1)</script>"u8.ToArray(), "photo.jpg"));
            Assert.Null(name);
            Assert.NotNull(error);
        }

        [Fact]
        public async Task RejectsOversizedFile()
        {
            var big = new byte[ImageStorage.MaxBytes + 1];
            Png.CopyTo(big, 0);
            var (name, error) = await Storage.SaveAsync(File(big, "big.png"));
            Assert.Null(name);
            Assert.NotNull(error);
        }

        [Theory]
        [InlineData("../secrets.json")]
        [InlineData("..\\..\\appsettings.json")]
        [InlineData("abc.png")]
        [InlineData("0123456789abcdef0123456789abcdef.exe")]
        [InlineData(null)]
        public void GetPathRejectsUnsafeNames(string? name) => Assert.Null(Storage.GetPath(name));

        public void Dispose()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}
