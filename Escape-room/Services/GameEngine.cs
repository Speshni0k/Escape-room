using System.Text.RegularExpressions;
using Escape_room.Models;

namespace Escape_room.Services
{
    // All game rules, without the database: the controller loads Run, Room (with Zones and their items)
    // and saves whatever the engine changed. Answers never leave the server.
    public static partial class GameEngine
    {
        [GeneratedRegex("\\s+")]
        private static partial Regex Spaces();

        public static string Normalize(string? s) => Spaces().Replace(s ?? "", " ").Trim().ToLowerInvariant();

        public static bool SameAnswer(string? a, string? b)
        {
            var na = Normalize(a);
            return na.Length > 0 && na == Normalize(b);
        }

        public static bool IsPuzzle(ZoneType t) => t is ZoneType.CodeLock or ZoneType.TextAnswer or ZoneType.Choice;

        // The smallest zone under the click wins, so a key on a table can be picked over the table.
        public static Zone? HitTest(IEnumerable<Zone> zones, int x, int y) =>
            zones.Where(z => SceneGeometry.Contains(z, x, y)).OrderBy(z => z.Width * z.Height).FirstOrDefault();

        public static bool Has(Run run, int itemId) => run.Inventory.Any(i => i.ItemId == itemId);

        public static GameOutcome Click(Run run, Room room, Zone zone)
        {
            var state = Peek(run, zone);
            var alreadyUsed = state?.IsSolved == true;
            if (zone.RequiresItemId is int need && !alreadyUsed && !Has(run, need))
                return new(zone.LockedText ?? "It won't budge. Maybe you need something for this.", OutcomeKind.Locked);

            switch (zone.Type)
            {
                case ZoneType.Clue:
                    if (zone.RequiresItemId != null && !alreadyUsed) { State(run, zone).IsSolved = true; Consume(run, zone); }
                    return new(zone.Text ?? "Nothing special.", OutcomeKind.Info);

                case ZoneType.Item:
                    if (alreadyUsed) return new("There is nothing else here.", OutcomeKind.Info);
                    State(run, zone).IsSolved = true;
                    Consume(run, zone);
                    if (zone.GivesItemId is int item) Give(run, item);
                    return new(zone.Text ?? $"You found: {zone.GivesItem?.Name ?? "something"}.", OutcomeKind.Success);

                case ZoneType.Exit:
                    Consume(run, zone);
                    return new(zone.Text ?? "The way forward is open.", OutcomeKind.Success, RoomCompleted: true);

                case ZoneType.CodeLock or ZoneType.TextAnswer or ZoneType.Choice:
                    if (alreadyUsed) return new(zone.SuccessText ?? "Already solved.", OutcomeKind.Info);
                    return new(zone.Text ?? "", OutcomeKind.Info, PuzzleZoneId: zone.Id);

                case ZoneType.Step:
                    return ClickStep(run, room, zone);

                case ZoneType.Switch:
                    var sw = State(run, zone);
                    sw.IsOn = !sw.IsOn;
                    return CheckMechanism(run, room)
                        ?? new($"{zone.Text ?? "You move it."} It is now {(sw.IsOn ? "on" : "off")}.", OutcomeKind.Info);
            }
            return new("Nothing happens.", OutcomeKind.Info);
        }

        public static GameOutcome Answer(Run run, Zone zone, string? answer)
        {
            if (!IsPuzzle(zone.Type)) return new("Nothing to answer here.", OutcomeKind.Fail);
            var state = State(run, zone);
            if (state.IsSolved) return new(zone.SuccessText ?? "Already solved.", OutcomeKind.Info);
            if (zone.RequiresItemId is int need && !Has(run, need))
                return new(zone.LockedText ?? "It won't budge. Maybe you need something for this.", OutcomeKind.Locked);

            var correct = zone.Type == ZoneType.CodeLock
                ? (answer ?? "").Trim() == zone.Answer
                : SameAnswer(answer, zone.Answer);
            if (!correct) return new("That's not it.", OutcomeKind.Fail, PuzzleZoneId: zone.Id);

            state.IsSolved = true;
            Consume(run, zone);
            if (zone.GivesItemId is int item) Give(run, item);
            return new(zone.SuccessText ?? "Correct!", OutcomeKind.Success, RoomCompleted: zone.CompletesRoom);
        }

        public static GameOutcome Combine(Run run, IEnumerable<ItemRecipe> recipes, int a, int b)
        {
            if (a == b || !Has(run, a) || !Has(run, b)) return new("Pick two different items from your inventory.", OutcomeKind.Fail);
            var recipe = recipes.FirstOrDefault(r => (r.ItemAId == a && r.ItemBId == b) || (r.ItemAId == b && r.ItemBId == a));
            if (recipe == null) return new("These don't fit together.", OutcomeKind.Fail);

            Take(run, a);
            Take(run, b);
            Give(run, recipe.ResultItemId);
            return new($"You combined them: {recipe.ResultItem?.Name ?? "something new"}.", OutcomeKind.Success);
        }

        public static List<string> Hints(Room room) =>
            new[] { room.Hint1, room.Hint2 }.Where(h => !string.IsNullOrWhiteSpace(h)).Select(h => h!).ToList();

        public static int HintsTaken(Run run, Room room) => run.RoomHints.FirstOrDefault(h => h.RoomId == room.Id)?.Count ?? 0;

        public static GameOutcome TakeHint(Run run, Room room)
        {
            var hints = Hints(room);
            var taken = run.RoomHints.FirstOrDefault(h => h.RoomId == room.Id);
            if ((taken?.Count ?? 0) >= hints.Count) return new("No more hints in this room.", OutcomeKind.Info);
            if (taken == null)
            {
                taken = new RunRoomHint { RunId = run.Id, RoomId = room.Id };
                run.RoomHints.Add(taken);
            }
            var hint = hints[taken.Count];
            taken.Count++;
            run.HintsUsed++;
            return new($"Hint: {hint}", OutcomeKind.Info);
        }

        public static DateTime Deadline(Run run, Quest quest) => run.StartedAt.AddMinutes(quest.TimeLimitMinutes);

        // Returns true when time ran out; the run is then marked lost.
        public static bool ExpireIfLate(Run run, Quest quest, DateTime now)
        {
            if (run.Status != RunStatus.InProgress || now <= Deadline(run, quest)) return false;
            run.Status = RunStatus.Lost;
            run.FinishedAt = Deadline(run, quest);
            return true;
        }

        // Rooms need their Zones loaded, so a revisited room remembers its solved mechanism.
        public static void AdvanceRoom(Run run, IEnumerable<Room> rooms, DateTime now)
        {
            var next = rooms.Where(r => r.Order > run.CurrentRoomOrder).OrderBy(r => r.Order).FirstOrDefault();
            if (next == null)
            {
                run.Status = RunStatus.Won;
                run.FinishedAt = now;
                return;
            }
            EnterRoom(run, next);
        }

        // Walking back into a room the player already reached, e.g. to fetch an item they left behind.
        public static bool GoBack(Run run, Room room)
        {
            if (room.Order > Math.Max(run.MaxRoomOrder, run.CurrentRoomOrder)) return false;
            EnterRoom(run, room);
            return true;
        }

        private static void EnterRoom(Run run, Room room)
        {
            run.MaxRoomOrder = Math.Max(Math.Max(run.MaxRoomOrder, run.CurrentRoomOrder), room.Order);
            run.CurrentRoomOrder = room.Order;
            // The mechanism state lives on its zones (marked solved when it fired), so it survives leaving the room.
            var mechanism = room.Zones.Where(z => z.Type is ZoneType.Step or ZoneType.Switch).ToList();
            run.MechanismSolved = mechanism.Count > 0 && mechanism.All(z => Peek(run, z)?.IsSolved == true);
            run.SequenceProgress = run.MechanismSolved ? mechanism.Count(z => z.Type == ZoneType.Step) : 0;
        }

        // Final time with hint penalties; only meaningful for won runs.
        public static TimeSpan Score(Run run, Quest quest) =>
            (run.FinishedAt ?? run.StartedAt) - run.StartedAt + TimeSpan.FromSeconds(run.HintsUsed * quest.HintPenaltySeconds);

        private static GameOutcome ClickStep(Run run, Room room, Zone zone)
        {
            var steps = room.Zones.Where(z => z.Type == ZoneType.Step).OrderBy(z => z.StepOrder).ToList();
            if (run.MechanismSolved || run.SequenceProgress >= steps.Count)
                return new(zone.Text ?? "Nothing more happens.", OutcomeKind.Info);

            if (steps[run.SequenceProgress].Id == zone.Id)
            {
                run.SequenceProgress++;
                return CheckMechanism(run, room) ?? new(zone.Text ?? "Something moves.", OutcomeKind.Info);
            }

            // Wrong order: start over (this click counts as the first step if it is one).
            run.SequenceProgress = steps[0].Id == zone.Id ? 1 : 0;
            return new($"{zone.Text ?? "You press it."} Nothing else happens.", OutcomeKind.Info);
        }

        private static GameOutcome? CheckMechanism(Run run, Room room)
        {
            if (run.MechanismSolved) return null;
            var steps = room.Zones.Count(z => z.Type == ZoneType.Step);
            var switches = room.Zones.Where(z => z.Type == ZoneType.Switch).ToList();
            if (steps == 0 && switches.Count == 0) return null;
            if (run.SequenceProgress < steps) return null;
            if (!switches.All(s => (Peek(run, s)?.IsOn ?? false) == s.SwitchTarget)) return null;

            run.MechanismSolved = true;
            foreach (var z in room.Zones.Where(z => z.Type is ZoneType.Step or ZoneType.Switch)) State(run, z).IsSolved = true;
            if (room.MechanismGivesItemId is int item) Give(run, item);
            return new(room.MechanismText ?? "Something clicks somewhere in the room.", OutcomeKind.Success,
                RoomCompleted: room.MechanismCompletesRoom);
        }

        private static RunZoneState? Peek(Run run, Zone zone) => run.ZoneStates.FirstOrDefault(s => s.ZoneId == zone.Id);

        private static RunZoneState State(Run run, Zone zone)
        {
            var state = Peek(run, zone);
            if (state == null)
            {
                state = new RunZoneState { RunId = run.Id, ZoneId = zone.Id };
                run.ZoneStates.Add(state);
            }
            return state;
        }

        private static void Give(Run run, int itemId)
        {
            if (!Has(run, itemId)) run.Inventory.Add(new RunItem { RunId = run.Id, ItemId = itemId });
        }

        private static void Take(Run run, int itemId) => run.Inventory.RemoveAll(i => i.ItemId == itemId);

        private static void Consume(Run run, Zone zone)
        {
            if (zone.ConsumesItem && zone.RequiresItemId is int need) Take(run, need);
        }
    }
}
