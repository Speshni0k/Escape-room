using System.Text;
using Escape_room.Services;
using Microsoft.AspNetCore.Http;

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

        [Fact]
        public async Task SavesUnderRandomNameIgnoringClientName()
        {
            var (name, error) = await Storage.SaveAsync(File(Png, "../../evil.exe"));
            Assert.Null(error);
            Assert.Matches("^[0-9a-f]{32}\\.png$", name);
            Assert.NotNull(Storage.GetPath(name));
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
