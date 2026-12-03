using System.Text.RegularExpressions;
using Escape_room.Models;

namespace Escape_room.Services
{
    // What each zone type needs to be playable. Returns (field, message) pairs; an empty field means the whole form.
    public static partial class ZoneRules
    {
        public const int MaxOptions = 6;

        [GeneratedRegex("^[0-9]{1,12}$")]
        private static partial Regex Digits();

        public static List<string> SplitOptions(string? options) =>
            (options ?? "").Split('\n').Select(o => o.Trim()).Where(o => o.Length > 0).ToList();

        public static List<(string Field, string Message)> Problems(Zone zone, IEnumerable<Zone> otherZonesInRoom)
        {
            var p = new List<(string, string)>();
            switch (zone.Type)
            {
                case ZoneType.Item when zone.GivesItemId == null:
                    p.Add((nameof(Zone.GivesItemId), "Choose the item this zone gives."));
                    break;
                case ZoneType.CodeLock when zone.Answer == null || !Digits().IsMatch(zone.Answer):
                    p.Add((nameof(Zone.Answer), "A code lock needs 1 to 12 digits."));
                    break;
                case ZoneType.TextAnswer when string.IsNullOrWhiteSpace(zone.Answer):
                    p.Add((nameof(Zone.Answer), "Write the answer players must type."));
                    break;
                case ZoneType.Choice:
                    var options = SplitOptions(zone.Options);
                    if (options.Count < 2 || options.Count > MaxOptions)
                        p.Add((nameof(Zone.Options), $"Write 2 to {MaxOptions} options, one per line."));
                    else if (options.Any(o => o.Length > 100))
                        p.Add((nameof(Zone.Options), "Each option must be 100 characters or shorter."));
                    else if (options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count)
                        p.Add((nameof(Zone.Options), "Options must be different."));
                    else if (!options.Any(o => GameEngine.SameAnswer(o, zone.Answer)))
                        p.Add((nameof(Zone.Answer), "The correct answer must be exactly one of the options."));
                    break;
                case ZoneType.Step when zone.StepOrder is not (>= 1 and <= 20):
                    p.Add((nameof(Zone.StepOrder), "Give the step a number from 1 to 20."));
                    break;
                case ZoneType.Step when otherZonesInRoom.Any(z => z.Type == ZoneType.Step && z.StepOrder == zone.StepOrder):
                    p.Add((nameof(Zone.StepOrder), "Another step in this room already has this number."));
                    break;
            }
            if (zone.X < 0 || zone.Y < 0 || zone.X + zone.Width > 100.01 || zone.Y + zone.Height > 100.01)
                p.Add(("", "The zone goes outside the image."));
            return p;
        }
    }
}
