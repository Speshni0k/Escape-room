using Escape_room.Models;
using Escape_room.Services;

namespace Escape_room.Tests
{
    public class QuestRulesTests
    {
        private static Zone Z(ZoneType type) => new() { Name = "z", Type = type, Width = 10, Height = 10 };

        [Theory]
        [InlineData("12ab")]
        [InlineData("")]
        [InlineData("1234567890123")]
        public void CodeLockNeedsDigits(string answer)
        {
            var z = Z(ZoneType.CodeLock);
            z.Answer = answer;
            Assert.Contains(ZoneRules.Problems(z, []), p => p.Field == nameof(Zone.Answer));
        }

        [Fact]
        public void ChoiceAnswerMustBeOneOfTheOptions()
        {
            var z = Z(ZoneType.Choice);
            z.Options = "Silver key\nIron key";
            z.Answer = "Gold key";
            Assert.NotEmpty(ZoneRules.Problems(z, []));
            z.Answer = "iron KEY";
            Assert.Empty(ZoneRules.Problems(z, []));
        }

        [Fact]
        public void StepNumbersMustBeUniqueInRoom()
        {
            var z = Z(ZoneType.Step);
            z.StepOrder = 2;
            var other = Z(ZoneType.Step);
            other.StepOrder = 2;
            Assert.NotEmpty(ZoneRules.Problems(z, [other]));
        }

        [Fact]
        public void ZoneMustStayInsideImage()
        {
            var z = Z(ZoneType.Clue);
            z.X = 95;
            Assert.NotEmpty(ZoneRules.Problems(z, []));
        }

        [Fact]
        public void QuestNeedsAWayOutOfEveryRoom()
        {
            var stuck = new Room { Title = "Hold", Image = "x", Zones = [Z(ZoneType.Clue)] };
            var quest = new Quest { AuthorId = "a", Title = "q", Rooms = [stuck] };
            Assert.Contains(QuestValidator.PublishProblems(quest), p => p.Contains("no way out"));

            var exit = Z(ZoneType.Exit);
            stuck.Zones.Add(exit);
            Assert.Empty(QuestValidator.PublishProblems(quest));
        }

        [Fact]
        public void SwitchesThatAllStayOffAreRejected()
        {
            var room = new Room { Title = "Engine", Image = "x", MechanismCompletesRoom = true, Zones = [Z(ZoneType.Switch), Z(ZoneType.Switch)] };
            var quest = new Quest { AuthorId = "a", Title = "q", Rooms = [room] };
            Assert.Contains(QuestValidator.PublishProblems(quest), p => p.Contains("switches"));
        }

        [Fact]
        public void EmptyQuestCannotBePublished()
        {
            Assert.NotEmpty(QuestValidator.PublishProblems(new Quest { AuthorId = "a", Title = "q" }));
        }
    }
}
