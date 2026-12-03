using Escape_room.Models;
using Escape_room.Services;

namespace Escape_room.Tests
{
    public class GameEngineTests
    {
        private static Run NewRun() => new() { Id = 1, UserId = "u", QuestId = 1, CurrentRoomOrder = 1, StartedAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc) };
        private static Room NewRoom(params Zone[] zones) => new() { Id = 1, Order = 1, Title = "Cabin", Image = "x.webp", Zones = zones.ToList() };
        private static Zone Z(int id, ZoneType type) => new() { Id = id, Name = $"z{id}", Type = type, Width = 10, Height = 10 };

        [Fact]
        public void CodeLockOpensRoomOnlyWithRightCode()
        {
            var lockZone = Z(1, ZoneType.CodeLock);
            lockZone.Answer = "1847";
            lockZone.CompletesRoom = true;
            var run = NewRun();
            var room = NewRoom(lockZone);

            Assert.Equal(1, GameEngine.Click(run, room, lockZone).PuzzleZoneId);
            var wrong = GameEngine.Answer(run, lockZone, "1234");
            Assert.Equal(OutcomeKind.Fail, wrong.Kind);
            Assert.False(wrong.RoomCompleted);
            Assert.True(GameEngine.Answer(run, lockZone, " 1847 ").RoomCompleted);
            Assert.Equal(OutcomeKind.Info, GameEngine.Answer(run, lockZone, "1847").Kind); // already solved
        }

        [Fact]
        public void RiddleIgnoresCaseAndSpaces()
        {
            var riddle = Z(1, ZoneType.TextAnswer);
            riddle.Answer = "the tide";
            var run = NewRun();
            Assert.Equal(OutcomeKind.Success, GameEngine.Answer(run, riddle, "  The   TIDE ").Kind);
        }

        [Fact]
        public void EmptyAnswerNeverMatches()
        {
            Assert.False(GameEngine.SameAnswer("  ", ""));
            Assert.False(GameEngine.SameAnswer(null, null));
        }

        [Fact]
        public void ZoneNeedingItemStaysLockedUntilPlayerHasIt()
        {
            var crank = Z(1, ZoneType.Item);
            crank.GivesItemId = 10;
            var door = Z(2, ZoneType.Exit);
            door.RequiresItemId = 10;
            door.ConsumesItem = true;
            var run = NewRun();
            var room = NewRoom(crank, door);

            Assert.Equal(OutcomeKind.Locked, GameEngine.Click(run, room, door).Kind);
            GameEngine.Click(run, room, crank);
            Assert.True(GameEngine.Has(run, 10));
            Assert.Equal("There is nothing else here.", GameEngine.Click(run, room, crank).Text);
            Assert.True(GameEngine.Click(run, room, door).RoomCompleted);
            Assert.False(GameEngine.Has(run, 10)); // used up
        }

        [Fact]
        public void StepsMustBeClickedInOrderAndWrongClickResets()
        {
            var s1 = Z(1, ZoneType.Step); s1.StepOrder = 1;
            var s2 = Z(2, ZoneType.Step); s2.StepOrder = 2;
            var s3 = Z(3, ZoneType.Step); s3.StepOrder = 3;
            var room = NewRoom(s1, s2, s3);
            room.MechanismCompletesRoom = true;
            room.MechanismGivesItemId = 7;
            var run = NewRun();

            GameEngine.Click(run, room, s1);
            GameEngine.Click(run, room, s3); // wrong
            Assert.Equal(0, run.SequenceProgress);

            GameEngine.Click(run, room, s1);
            GameEngine.Click(run, room, s2);
            var done = GameEngine.Click(run, room, s3);
            Assert.True(done.RoomCompleted);
            Assert.True(run.MechanismSolved);
            Assert.True(GameEngine.Has(run, 7));
        }

        [Fact]
        public void WrongClickOnFirstStepRestartsFromOne()
        {
            var s1 = Z(1, ZoneType.Step); s1.StepOrder = 1;
            var s2 = Z(2, ZoneType.Step); s2.StepOrder = 2;
            var room = NewRoom(s1, s2);
            var run = NewRun();
            GameEngine.Click(run, room, s1);
            GameEngine.Click(run, room, s1);
            Assert.Equal(1, run.SequenceProgress);
        }

        [Fact]
        public void SwitchesSolveWhenAllMatchTargets()
        {
            var a = Z(1, ZoneType.Switch); a.SwitchTarget = true;
            var b = Z(2, ZoneType.Switch); b.SwitchTarget = false;
            var c = Z(3, ZoneType.Switch); c.SwitchTarget = true;
            var room = NewRoom(a, b, c);
            room.MechanismText = "The beacon lights up.";
            var run = NewRun();

            GameEngine.Click(run, room, a);
            GameEngine.Click(run, room, b); // b on: wrong
            Assert.False(GameEngine.Click(run, room, c).Text.Contains("beacon"));
            var solved = GameEngine.Click(run, room, b); // b back off
            Assert.Equal("The beacon lights up.", solved.Text);
            Assert.True(run.MechanismSolved);
        }

        [Fact]
        public void CombineNeedsBothItemsAndARecipe()
        {
            var run = NewRun();
            var recipes = new[] { new ItemRecipe { ItemAId = 1, ItemBId = 2, ResultItemId = 3, ResultItem = new Item { Name = "Hook on a rope" } } };
            Assert.Equal(OutcomeKind.Fail, GameEngine.Combine(run, recipes, 1, 2).Kind);

            run.Inventory.Add(new RunItem { ItemId = 1 });
            run.Inventory.Add(new RunItem { ItemId = 2 });
            var result = GameEngine.Combine(run, recipes, 2, 1);
            Assert.Equal(OutcomeKind.Success, result.Kind);
            Assert.True(GameEngine.Has(run, 3));
            Assert.False(GameEngine.Has(run, 1) || GameEngine.Has(run, 2));
        }

        [Fact]
        public void HintsRunOutAndCountTowardsPenalty()
        {
            var room = NewRoom();
            room.Hint1 = "Look up.";
            var run = NewRun();
            Assert.Equal("Hint: Look up.", GameEngine.TakeHint(run, room).Text);
            Assert.Equal("No more hints in this room.", GameEngine.TakeHint(run, room).Text);
            Assert.Equal(1, run.HintsUsed);

            // Leaving and coming back keeps the hint: it is shown again, not charged again.
            var other = new Room { Id = 2, Order = 2, Title = "Next", Image = "n", Hint1 = "Look down." };
            GameEngine.AdvanceRoom(run, [room, other], DateTime.UtcNow);
            Assert.Equal(0, GameEngine.HintsTaken(run, other));
            GameEngine.GoBack(run, room);
            Assert.Equal(1, GameEngine.HintsTaken(run, room));
            Assert.Equal("No more hints in this room.", GameEngine.TakeHint(run, room).Text);
            Assert.Equal(1, run.HintsUsed);

            var quest = new Quest { AuthorId = "a", Title = "q", HintPenaltySeconds = 60 };
            run.FinishedAt = run.StartedAt.AddMinutes(5);
            Assert.Equal(TimeSpan.FromMinutes(6), GameEngine.Score(run, quest));
        }

        [Fact]
        public void AdvanceSkipsGapsAndWinsAfterLastRoom()
        {
            var rooms = new[] { new Room { Order = 1, Title = "a", Image = "a" }, new Room { Order = 4, Title = "b", Image = "b" } };
            var run = NewRun();
            run.SequenceProgress = 2;
            GameEngine.AdvanceRoom(run, rooms, DateTime.UtcNow);
            Assert.Equal(4, run.CurrentRoomOrder);
            Assert.Equal(0, run.SequenceProgress);
            GameEngine.AdvanceRoom(run, rooms, DateTime.UtcNow);
            Assert.Equal(RunStatus.Won, run.Status);
        }

        [Fact]
        public void PlayerCanGoBackButNotAheadAndSolvedMechanismStaysSolved()
        {
            var lever = Z(1, ZoneType.Switch); lever.SwitchTarget = true;
            var first = NewRoom(lever);
            first.MechanismGivesItemId = 9;
            var exit = Z(2, ZoneType.Exit);
            var second = new Room { Id = 2, Order = 2, Title = "Hold", Image = "y", Zones = [exit] };
            var third = new Room { Id = 3, Order = 3, Title = "Deck", Image = "z" };
            var run = NewRun();
            run.MaxRoomOrder = 1;

            GameEngine.Click(run, first, lever);
            Assert.True(run.MechanismSolved);
            Assert.False(GameEngine.GoBack(run, second)); // not reached yet

            GameEngine.AdvanceRoom(run, [first, second, third], DateTime.UtcNow);
            Assert.Equal(2, run.CurrentRoomOrder);
            Assert.False(run.MechanismSolved);

            Assert.True(GameEngine.GoBack(run, first));
            Assert.Equal(1, run.CurrentRoomOrder);
            Assert.True(run.MechanismSolved);     // still solved, no second reward
            Assert.Equal(2, run.MaxRoomOrder);
            Assert.True(GameEngine.GoBack(run, second));
            Assert.False(GameEngine.GoBack(run, third));
        }

        [Fact]
        public void RunExpiresAfterTimeLimit()
        {
            var quest = new Quest { AuthorId = "a", Title = "q", TimeLimitMinutes = 10 };
            var run = NewRun();
            Assert.False(GameEngine.ExpireIfLate(run, quest, run.StartedAt.AddMinutes(9)));
            Assert.True(GameEngine.ExpireIfLate(run, quest, run.StartedAt.AddMinutes(11)));
            Assert.Equal(RunStatus.Lost, run.Status);
        }

        [Fact]
        public void HitTestPicksSmallestZoneUnderClick()
        {
            var table = new Zone { Id = 1, Name = "table", X = 0, Y = 0, Width = 50, Height = 50 };
            var key = new Zone { Id = 2, Name = "key", X = 10, Y = 10, Width = 5, Height = 5 };
            Assert.Equal(2, GameEngine.HitTest([table, key], 115, 70)!.Id);
            Assert.Equal(1, GameEngine.HitTest([table, key], 300, 200)!.Id);
            Assert.Null(GameEngine.HitTest([table, key], 900, 500));
        }
    }
}
