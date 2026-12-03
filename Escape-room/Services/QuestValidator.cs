using Escape_room.Models;

namespace Escape_room.Services
{
    // Checks that a quest can actually be finished before it goes public.
    public static class QuestValidator
    {
        private static readonly ZoneType[] Puzzles = [ZoneType.CodeLock, ZoneType.TextAnswer, ZoneType.Choice];

        // Rooms and zones must be loaded.
        public static List<string> PublishProblems(Quest quest)
        {
            var problems = new List<string>();
            if (quest.Rooms.Count == 0) problems.Add("Add at least one room.");

            foreach (var room in quest.Rooms.OrderBy(r => r.Order))
            {
                var hasMechanism = room.Zones.Any(z => z.Type is ZoneType.Step or ZoneType.Switch);
                var canLeave = room.Zones.Any(z => z.Type == ZoneType.Exit)
                    || room.Zones.Any(z => Puzzles.Contains(z.Type) && z.CompletesRoom)
                    || (hasMechanism && room.MechanismCompletesRoom);
                if (!canLeave)
                    problems.Add($"Room \"{room.Title}\" has no way out: add an Exit zone, a puzzle that opens the next room, or a mechanism that does.");
                var switches = room.Zones.Where(z => z.Type == ZoneType.Switch).ToList();
                if (switches.Count > 0 && switches.All(s => !s.SwitchTarget) && !room.Zones.Any(z => z.Type == ZoneType.Step))
                    problems.Add($"Room \"{room.Title}\": all switches start off, so at least one must need to be on.");
                if (room.MechanismCompletesRoom && !hasMechanism)
                    problems.Add($"Room \"{room.Title}\" opens by a mechanism but has no Step or Switch zones.");
            }
            return problems;
        }
    }
}
