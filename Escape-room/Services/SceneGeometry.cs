using Escape_room.Models;

namespace Escape_room.Services
{
    // Room images are always shown at a fixed 960x540 (16:9), so a click from <input type="image">
    // can be turned into percents without JavaScript.
    public static class SceneGeometry
    {
        public const int Width = 960;
        public const int Height = 540;

        // The game screen renders the scene at each of these widths; CSS media queries show the one that fits
        // the screen, and its form posts its width so the click can be scaled back to 960x540.
        public static readonly int[] DisplayWidths = [960, 880, 640, 480, 336];

        public static int DisplayHeight(int width) => width * Height / Width;

        // Unknown widths (a tampered form) are treated as the full size; clicks are clamped later anyway.
        public static (int X, int Y) FromDisplay(int x, int y, int displayWidth)
        {
            if (!DisplayWidths.Contains(displayWidth) || displayWidth == Width) return (x, y);
            return ((int)Math.Round(x * (double)Width / displayWidth), (int)Math.Round(y * (double)Width / displayWidth));
        }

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
