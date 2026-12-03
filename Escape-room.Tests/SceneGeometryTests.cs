using Escape_room.Models;
using Escape_room.Services;

namespace Escape_room.Tests
{
    public class SceneGeometryTests
    {
        [Fact]
        public void RectFromCornersWorksInAnyClickOrder()
        {
            var a = SceneGeometry.RectFromCorners(96, 54, 480, 270);
            var b = SceneGeometry.RectFromCorners(480, 270, 96, 54);
            Assert.Equal(a, b);
            Assert.Equal((10.0, 10.0, 40.0, 40.0), a);
        }

        [Theory]
        [InlineData(480, 240, 135, 480, 270)]   // half size: doubled
        [InlineData(336, 168, 94, 480, 269)]    // phone size
        [InlineData(960, 100, 50, 100, 50)]     // full size: unchanged
        [InlineData(123, 100, 50, 100, 50)]     // tampered width: treated as full size
        public void ClicksOnSmallerScenesScaleBack(int width, int x, int y, int ex, int ey)
        {
            Assert.Equal((ex, ey), SceneGeometry.FromDisplay(x, y, width));
        }

        [Fact]
        public void ClicksOutsideTheImageAreClamped()
        {
            Assert.Equal((100.0, 0.0), SceneGeometry.ToPercent(5000, -20));
        }

        [Fact]
        public void ContainsChecksTheZoneRectangle()
        {
            var zone = new Zone { Name = "Clock", X = 10, Y = 10, Width = 40, Height = 40 };
            Assert.True(SceneGeometry.Contains(zone, 200, 100));
            Assert.False(SceneGeometry.Contains(zone, 600, 100));
            Assert.False(SceneGeometry.Contains(zone, 200, 400));
        }
    }
}
