using Escape_room.Models;

namespace Escape_room.Services
{
    // Room images are always shown at a fixed 960x540 (16:9), so a click from <input type="image">
    // can be turned into percents without JavaScript.
    public static class SceneGeometry
    {
        public const int Width = 960;
        public const int Height = 540;

        public static (double X, double Y) ToPercent(int x, int y) =>
            (Math.Clamp(x * 100.0 / Width, 0, 100), Math.Clamp(y * 100.0 / Height, 0, 100));

        public static (double X, double Y, double W, double H) RectFromCorners(int x1, int y1, int x2, int y2)
        {
            var a = ToPercent(x1, y1);
            var b = ToPercent(x2, y2);
            return (Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        public static bool Contains(Zone zone, int x, int y)
        {
            var (px, py) = ToPercent(x, y);
            return px >= zone.X && px <= zone.X + zone.Width && py >= zone.Y && py <= zone.Y + zone.Height;
        }
    }
}
