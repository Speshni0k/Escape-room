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
  DTOs/          data coming in from forms, by area: Account/, Profile/, Studio/   (XxxDto)
  Filters/       MVC filters, e.g. [RequireProfile] (nickname required)
  Game/          game rules with no web or database code: GameEngine, QuestValidator, ZoneRules, SceneGeometry
  Middleware/    request pipeline pieces, e.g. SecurityHeadersMiddleware
  Migrations/    EF Core migrations
  Models/        database entities only (Quest, Room, Zone, Item, Run...)
  Security/      lockout, roles, quest visibility, network guard for picture links, rate limit names
  Services/      injected services, each as IXxxService + XxxService (images, picture links, quest deletion, leaderboard, email)
  ViewModels/    data a page shows, by area: Admin/, Play/, Profile/, Quests/, Shared/, Studio/   (XxxViewModel)
  Views/         Razor views
  wwwroot/       CSS, placeholder images, Bootstrap CSS
  GlobalUsings.cs  namespaces shared by every file
Escape-room.Tests/  xUnit tests for the game rules, geometry, validation and security helpers
```

### Naming

| Kind | Folder | Name |
|---|---|---|
| Form data coming in | `DTOs/<Area>/` | `QuestFormDto`, `LoginDto` |
| Data a page shows | `ViewModels/<Area>/` | `PlayViewModel`, `QuestCardViewModel` |
| Injected service | `Services/` | `IImageStorageService` + `ImageStorageService` |
| Middleware | `Middleware/` | `SecurityHeadersMiddleware` |
| Database table | `Models/` | `Quest`, `Room` (no suffix) |

Controllers never take a database entity from a form, only a DTO, so a player can't set fields like `AuthorId` or `IsHidden` by editing the form.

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

All game rules live in `Game/GameEngine.cs` and have no web or database code, so they're easy to test.

## Images

Uploads and picture links are re-encoded to WebP with SkiaSharp. This strips EXIF data, applies orientation, limits the size to 1920 px wide and 5 MB, and refuses decompression bombs. Images are stored in the database (`Images` table) and served by `ImagesController` to logged-in users. A cleanup at startup deletes images no quest, room, zone or item uses any more.
