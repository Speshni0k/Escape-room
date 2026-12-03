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
