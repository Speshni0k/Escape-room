using System.Text;
using Escape_room.Services;
using Microsoft.AspNetCore.Http;
using SkiaSharp;

namespace Escape_room.Tests
{
    // Covers the checks that run before anything is stored; storing itself is a plain database insert.
    public class ImageStorageServiceTests
    {
        private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
        private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];
        private static readonly byte[] Webp = Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBPVP8 ");

        private static IFormFile File(byte[] bytes, string name) =>
            new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Image", name);

        private static byte[] RealPng(int width, int height)
        {
            using var bitmap = new SKBitmap(width, height);
            bitmap.Erase(SKColors.SaddleBrown);
            using var image = SKImage.FromBitmap(bitmap);
            return image.Encode(SKEncodedImageFormat.Png, 100).ToArray();
        }

        // 3x2 picture with a red pixel in the top-left corner; everything else blue.
        private static SKBitmap Marked()
        {
            var b = new SKBitmap(3, 2);
            b.Erase(SKColors.Blue);
            b.SetPixel(0, 0, SKColors.Red);
            return b;
        }

        [Fact]
        public void DetectsRealImageTypes()
        {
            Assert.Equal("png", ImageStorageService.DetectExtension(Png));
            Assert.Equal("jpg", ImageStorageService.DetectExtension(Jpg));
            Assert.Equal("webp", ImageStorageService.DetectExtension(Webp));
        }

        [Fact]
        public void RejectsNonImages()
        {
            Assert.Null(ImageStorageService.DetectExtension("MZ executable"u8));
            Assert.Null(ImageStorageService.DetectExtension("<svg onload=x>"u8));
            Assert.Null(ImageStorageService.DetectExtension([]));
        }

        [Fact]
        public async Task ReEncodesAnyNameToWebp()
        {
            var (webp, error) = await ImageStorageService.PrepareAsync(File(RealPng(64, 36), "../../evil.exe"));
            Assert.Null(error);
            Assert.Equal("webp", ImageStorageService.DetectExtension(webp));
        }

        [Fact]
        public async Task RejectsBrokenFileWithImageHeader()
        {
            var (webp, error) = await ImageStorageService.PrepareAsync(File(Png, "fake.png"));
            Assert.Null(webp);
            Assert.NotNull(error);
        }

        [Fact]
        public async Task RejectsHtmlRenamedToJpg()
        {
            var (webp, error) = await ImageStorageService.PrepareAsync(File("<script>alert(1)</script>"u8.ToArray(), "photo.jpg"));
            Assert.Null(webp);
            Assert.NotNull(error);
        }

        [Fact]
        public async Task RejectsOversizedFile()
        {
            var big = new byte[ImageStorageService.MaxBytes + 1];
            Png.CopyTo(big, 0);
            var (webp, error) = await ImageStorageService.PrepareAsync(File(big, "big.png"));
            Assert.Null(webp);
            Assert.NotNull(error);
        }

        [Fact]
        public void ShrinksHugeImages()
        {
            var webp = ImageStorageService.ReEncode(RealPng(3000, 1000))!;
            using var bitmap = SKBitmap.Decode(webp);
            Assert.Equal(1920, bitmap.Width);
            Assert.Equal(640, bitmap.Height);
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
            using var dst = ImageStorageService.Orient(src, origin);
            Assert.Equal((w, h), (dst.Width, dst.Height));
            Assert.Equal(SKColors.Red, dst.GetPixel(redX, redY));
            Assert.Equal(1, Enumerable.Range(0, w * h).Count(i => dst.GetPixel(i % w, i / w) == SKColors.Red));
        }

        [Theory]
        [InlineData("../secrets.json")]
        [InlineData("..\\..\\appsettings.json")]
        [InlineData("0123456789abcdef0123456789abcdef.png")]
        [InlineData("0123456789abcdef0123456789abcdef.exe")]
        [InlineData(null)]
        public void RejectsUnsafeNames(string? name) => Assert.False(ImageStorageService.IsSafeName(name));

        [Fact]
        public void AcceptsGeneratedNames() => Assert.True(ImageStorageService.IsSafeName($"{Guid.NewGuid():N}.webp"));
    }
}
