# Architecture

ASP.NET Core MVC on .NET 10, Entity Framework Core with PostgreSQL (Npgsql), ASP.NET Identity for accounts. Server-rendered HTML only: **the site has no JavaScript at all**, and the Content Security Policy blocks scripts entirely.

## Project layout

```
Escape-room/
  Areas/
    Admin/       moderation: hide or delete quests, ban authors, handle reports
    Identity/    account pages that replace Identity's defaults (login, password reset, nickname, 2FA with QR)
    Studio/      quest editor: quests, rooms, zones, items, combinations
  Controllers/   catalog, quest page, game (PlayController), author pages, images
  Data/          DbContext, admin seeding, unused-image cleanup
  Migrations/    EF Core migrations
  Models/        entities and view models, one type per file
  Security/      lockout, profile check, network guard for picture links
  Services/      game rules (GameEngine), validation, image storage, email
  Views/         Razor views
  wwwroot/       CSS, placeholder images, Bootstrap CSS
Escape-room.Tests/  xUnit tests for the game rules, geometry, validation and security helpers
```

## Playing without JavaScript

- **Clicks.** A room is an `<input type="image">`. Clicking it submits the form with the click position (`scene.x`, `scene.y`), and the server checks which zone was hit.
- **Any screen size.** The scene is drawn at a fixed 960×540. CSS picks one of five sizes (960, 880, 640, 480, 336 px wide), and a hidden `w` field tells the server which one was clicked, so it can scale the point back (`SceneGeometry.FromDisplay`).
- **After every action**, the server saves the run and redirects back to the game page (post/redirect/get). A refresh never repeats a move. A `#play` anchor scrolls the page back to the scene, and the message travels in TempData.
- **Timer.** The countdown is pure CSS (`@property` animation). A `<meta http-equiv="refresh">` sends the player to the time-up page when the time runs out. The server always checks the real deadline itself (`GameEngine.ExpireIfLate`).
- **Star ratings** are radio buttons styled with CSS.

## A click, step by step

1. `PlayController.Click` loads the run with its inventory, zone states and hints in **one** database query, then loads the current room with its zones.
2. It checks that the run belongs to this player, the quest is still visible, and time hasn't run out.
3. `GameEngine.Click` applies the rules and returns an outcome (text, success or failure, maybe "room completed").
4. The run is saved and the browser is redirected to the game page, which shows the outcome.

All game rules live in `Services/GameEngine.cs` and have no web or database code, so they're easy to test.

## Images

Uploads and picture links are re-encoded to WebP with SkiaSharp. This strips EXIF data, applies orientation, limits the size to 1920 px wide and 5 MB, and refuses decompression bombs. Images are stored in the database (`Images` table) and served by `ImagesController` to logged-in users. A cleanup at startup deletes images no quest, room, zone or item uses any more.
