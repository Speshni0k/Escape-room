# Escape Room

**Online escape rooms that players build themselves.** Upload a picture of a room, mark the objects on it, and turn them into clues, locks, riddles, levers and hidden items. Other players solve it against the clock and compete for the fastest escape.

**Live site:** https://escape-room-1lzd.onrender.com. Free hosting sleeps when idle, so the first visit can take up to a minute.

![Quest catalog](docs/images/catalog.png)

## How it works

### For players

Pick a quest from the catalog, press **Start the clock**, and look around the room by clicking on it. Pick up items, combine them in your inventory, crack codes and riddles, and find the way into the next room before time runs out. Stuck? Take a hint, at the cost of a time penalty. Escape, see your place on the leaderboard and rate the quest.

| A quest page | Inside a room |
|---|---|
| ![Quest page with cover, details and leaderboard](docs/images/quest-page.png) | ![Playing a room with the countdown](docs/images/playing.png) |

### For authors

Anyone with an account can create quests in **My quests**. No coding and no special tools: a quest is built entirely in the browser.

1. Add rooms in the order players go through them, each with a picture, a short story and up to two hints.
2. Mark clickable zones on the picture with two clicks, one for each corner.
3. Choose what each zone does: show a clue, give an item, open a code lock or a riddle, offer a multiple choice, act as a step in a sequence or as a lever, or lead to the next room.
4. Add items and combinations ("a brass hand and a clock face make a mended clock"), and lock zones until the player has the right item.
5. Test-play the quest and publish it. The site checks that every room can actually be finished.

![Marking zones on a room picture](docs/images/zone-editor.png)

### For moderators

Players can report a quest. Moderators see the reports and can hide or delete quests, and block or remove accounts that break the rules.

## What makes it special

- **Works in any browser, with no JavaScript at all.** The whole game runs on the server, so it's fast, light and works on phones and old devices.
- **Built for privacy.** Players only ever see each other's nicknames. There are no trackers, analytics or ads, and uploaded photos are cleaned of hidden data such as GPS location. See the [privacy page](https://escape-room-1lzd.onrender.com/Home/Privacy).
- **Secure by design:**
  - email confirmation, password reset by link and optional two-factor sign-in;
  - lockout after repeated wrong passwords;
  - strict security headers and rate limits;
  - every edit is checked against its owner.
- **Fair scoring:** escape time plus a penalty for every hint, and authors can't climb their own leaderboard or rate their own quests.

## Built with

ASP.NET Core MVC on .NET 10, Entity Framework Core, PostgreSQL on Supabase, ASP.NET Identity, SkiaSharp for images. Hosted on Render from a Docker image, with email through Brevo.

## Run it yourself

1. Create `secrets.json` next to this README (it is git-ignored):

   ```json
   {
     "ConnectionStrings:DefaultConnection": "Host=<pooler-host>;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<password>;SSL Mode=Require",
     "Admin:Email": "you@example.com"
   }
   ```

2. Create the tables: `dotnet ef database update --project Escape-room`
3. Run: `dotnet run --project Escape-room --launch-profile https` (or the `https` profile in Visual Studio).
4. Register with the `Admin:Email` address and restart the site. That account becomes the moderator.

Tests: `dotnet test`

## Documentation

More in [`docs`](docs/README.md): [architecture](docs/architecture.md), [quest authoring](docs/quest-authoring.md), [settings and secrets](docs/environment.md), [database](docs/database-setup.md), [deployment](docs/deployment.md) and [security](docs/security.md).
