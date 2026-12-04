using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Escape_room.Data;
using Escape_room.Models;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Controllers
{
    // The game screen. Every action reloads the run from the database, checks it belongs to this player,
    // checks the clock, lets GameEngine apply the rules, saves and redirects back (post/redirect/get).
    [RequireProfile]
    [Route("play/{runId:int}")]
    public class PlayController(ApplicationDbContext db, ILeaderboardService leaderboard) : Controller
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet("")]
        public async Task<IActionResult> Index(int runId)
        {
            var (run, room, result) = await LoadAsync(runId);
            if (result != null) return result;

            var allRooms = await db.Rooms.Where(r => r.QuestId == run!.QuestId).OrderBy(r => r.Order)
                .Select(r => new { r.Order, r.Title }).ToListAsync();
            var rooms = allRooms.Select(r => r.Order).ToList();
            var reached = Math.Max(run!.MaxRoomOrder, run.CurrentRoomOrder);
            var hints = GameEngine.Hints(room!);
            PuzzleViewModel? puzzle = null;
            if (TempData["Puzzle"] is int puzzleId && room!.Zones.FirstOrDefault(z => z.Id == puzzleId) is { } pz && GameEngine.IsPuzzle(pz.Type))
                puzzle = new PuzzleViewModel(pz.Id, pz.Name, pz.Type, pz.Text, ZoneRules.SplitOptions(pz.Options));

            return View(new PlayViewModel
            {
                Run = run,
                Quest = run.Quest,
                Room = room!,
                RoomNumber = rooms.IndexOf(room!.Order) + 1,
                RoomCount = rooms.Count,
                SecondsLeft = Math.Max(0, (int)Math.Ceiling((GameEngine.Deadline(run, run.Quest) - DateTime.UtcNow).TotalSeconds)),
                Inventory = run.Inventory.Select(i => i.Item).OrderBy(i => i.Name).ToList(),
                HintsShown = hints.Take(GameEngine.HintsTaken(run, room!)).ToList(),
                HintsLeft = hints.Count - GameEngine.HintsTaken(run, room!),
                Message = TempData["Message"] as string,
                MessageKind = Enum.TryParse<OutcomeKind>(TempData["Kind"] as string, out var kind) ? kind : OutcomeKind.Info,
                Puzzle = puzzle,
                CloseUpImage = TempData["CloseUp"] as string,
                VisitedRooms = allRooms.Where(r => r.Order <= reached).Select(r => (r.Order, r.Title)).ToList(),
            });
        }

        [HttpPost("go")]
        public async Task<IActionResult> Go(int runId, int order)
        {
            var (run, _, result) = await LoadAsync(runId);
            if (result != null) return result;

            var target = await db.Rooms.Include(r => r.Zones).FirstOrDefaultAsync(r => r.QuestId == run!.QuestId && r.Order == order);
            var outcome = target != null && GameEngine.GoBack(run!, target)
                ? new GameOutcome($"You go to {target.Title}.", OutcomeKind.Info)
                : new GameOutcome("You can't go there yet.", OutcomeKind.Fail);
            return await FinishAsync(run!, outcome);
        }

        [HttpPost("click")]
        public async Task<IActionResult> Click(int runId, [FromForm(Name = "scene.x")] int x, [FromForm(Name = "scene.y")] int y, int w = SceneGeometry.Width)
        {
            var (run, room, result) = await LoadAsync(runId);
            if (result != null) return result;
            (x, y) = SceneGeometry.FromDisplay(x, y, w);

            var zone = GameEngine.HitTest(room!.Zones, x, y);
            var outcome = zone == null
                ? new GameOutcome("Nothing interesting there.", OutcomeKind.Info)
                : GameEngine.Click(run!, room, zone);
            // A close-up is only shown once the zone is reachable (not while it is locked behind an item).
            if (zone?.CloseUpImage != null && outcome.Kind != OutcomeKind.Locked && !outcome.RoomCompleted)
                TempData["CloseUp"] = zone.CloseUpImage;
            return await FinishAsync(run!, outcome);
        }

        [HttpPost("answer")]
        public async Task<IActionResult> Answer(int runId, int zoneId, [StringLength(200)] string? answer)
        {
            var (run, room, result) = await LoadAsync(runId);
            if (result != null) return result;

            // Only zones of the room the player is in; the id from the form is not trusted.
            var zone = room!.Zones.FirstOrDefault(z => z.Id == zoneId);
            if (zone == null || !ModelState.IsValid) return RedirectToAction(nameof(Index), new { runId });
            return await FinishAsync(run!, GameEngine.Answer(run!, zone, answer));
        }

        [HttpPost("combine")]
        public async Task<IActionResult> Combine(int runId, int[] items)
        {
            var (run, _, result) = await LoadAsync(runId);
            if (result != null) return result;

            var outcome = items.Length != 2
                ? new GameOutcome("Tick exactly two items to combine.", OutcomeKind.Fail)
                : GameEngine.Combine(run!, await db.Recipes.Include(r => r.ResultItem).Where(r => r.QuestId == run!.QuestId).ToListAsync(), items[0], items[1]);
            return await FinishAsync(run!, outcome);
        }

        [HttpPost("hint")]
        public async Task<IActionResult> Hint(int runId)
        {
            var (run, room, result) = await LoadAsync(runId);
            if (result != null) return result;
            return await FinishAsync(run!, GameEngine.TakeHint(run!, room!));
        }

        [HttpPost("give-up")]
        public async Task<IActionResult> GiveUp(int runId)
        {
            var (run, _, result) = await LoadAsync(runId);
            if (result != null) return result;
            run!.Status = RunStatus.Lost;
            run.FinishedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Result), new { runId });
        }

        // The page reloads itself here (meta refresh) the moment the timer hits zero.
        [HttpGet("time-up")]
        public async Task<IActionResult> TimeUp(int runId)
        {
            var (_, _, result) = await LoadAsync(runId);
            return result ?? RedirectToAction(nameof(Index), new { runId });
        }

        [HttpGet("result")]
        public async Task<IActionResult> Result(int runId)
        {
            var run = await db.Runs.AsNoTracking().Include(r => r.Quest).FirstOrDefaultAsync(r => r.Id == runId && r.UserId == UserId);
            if (run == null) return NotFound();
            if (run.Status == RunStatus.InProgress) return RedirectToAction(nameof(Index), new { runId });

            var board = await leaderboard.ForQuestAsync(run.Quest);
            return View(new ResultViewModel
            {
                Run = run,
                Quest = run.Quest,
                Time = GameEngine.Score(run, run.Quest),
                Rank = board.FirstOrDefault(r => r.UserId == UserId)?.Rank,
                Leaderboard = board.Take(10).ToList(),
                CanRate = run.Status == RunStatus.Won && run.Quest.AuthorId != UserId,
                MyStars = await db.Ratings.Where(r => r.QuestId == run.QuestId && r.UserId == UserId).Select(r => (int?)r.Stars).FirstOrDefaultAsync(),
            });
        }

        // Loads the player's own run with the current room. Returns a result instead when the run
        // is not theirs, is over, ran out of time, or the quest is no longer visible to them.
        private async Task<(Run? Run, Room? Room, IActionResult? Result)> LoadAsync(int runId)
        {
            var run = await db.Runs
                .Include(r => r.Quest)
                .Include(r => r.Inventory).ThenInclude(i => i.Item)
                .Include(r => r.ZoneStates)
                .Include(r => r.RoomHints)
                // One round trip to the database instead of four: the lists are short, so the joined rows stay few.
                .AsSingleQuery()
                .FirstOrDefaultAsync(r => r.Id == runId && r.UserId == UserId);
            if (run == null || !QuestAccess.CanSee(run.Quest, UserId, User.IsInRole(Roles.Admin))) return (null, null, NotFound());
            if (run.Status != RunStatus.InProgress) return (null, null, RedirectToAction(nameof(Result), new { runId }));
            if (GameEngine.ExpireIfLate(run, run.Quest, DateTime.UtcNow))
            {
                await db.SaveChangesAsync();
                return (null, null, RedirectToAction(nameof(Result), new { runId }));
            }

            var room = await db.Rooms.Include(r => r.Zones).ThenInclude(z => z.GivesItem)
                .FirstOrDefaultAsync(r => r.QuestId == run.QuestId && r.Order == run.CurrentRoomOrder);
            if (room == null)
            {
                // The author deleted the room the player was in: move on to the next one.
                var rooms = await db.Rooms.Include(r => r.Zones).Where(r => r.QuestId == run.QuestId).ToListAsync();
                GameEngine.AdvanceRoom(run, rooms, DateTime.UtcNow);
                await db.SaveChangesAsync();
                return (null, null, RedirectToAction(run.Status == RunStatus.InProgress ? nameof(Index) : nameof(Result), new { runId }));
            }
            return (run, room, null);
        }

        private async Task<IActionResult> FinishAsync(Run run, GameOutcome outcome)
        {
            if (outcome.RoomCompleted)
                GameEngine.AdvanceRoom(run, await db.Rooms.Include(r => r.Zones).Where(r => r.QuestId == run.QuestId).ToListAsync(), DateTime.UtcNow);
            await db.SaveChangesAsync();

            if (run.Status != RunStatus.InProgress) return RedirectToAction(nameof(Result), new { runId = run.Id });
            TempData["Message"] = outcome.RoomCompleted ? $"{outcome.Text} You move on to the next room." : outcome.Text;
            TempData["Kind"] = outcome.Kind.ToString();
            if (outcome.PuzzleZoneId is int z) TempData["Puzzle"] = z;
            // #play scrolls the browser back to the game after every action, no JavaScript needed.
            return RedirectToAction(nameof(Index), null, new { runId = run.Id }, "play");
        }
    }
}
