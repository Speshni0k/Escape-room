# Escape Room

Online escape rooms built by players. Upload a picture of a room, mark clickable objects on it and turn them into clues, locks, riddles, levers and hidden items. Others play against the clock and compete on the leaderboard.

ASP.NET Core MVC (.NET 10), PostgreSQL (Supabase), no JavaScript.

## What's inside

- **Studio**: every player builds their own quests: rooms, zones, items, combinations, close-up pictures.
- **Zone types**: clue, item, exit, code lock, riddle (text answer), multiple choice, steps in the right order, switches. Zones can require an item and use it up.
- **Game**: clicking the scene, inventory with examine and combine, hints with a time penalty, going back to earlier rooms, countdown, results, leaderboard, 1-5 star ratings.
- **Moderation** (Admin role): reports, hiding quests, banning and deleting accounts.
- **Security**: 12+ character passwords, lockout after 5 failed logins, `__Host-` cookies, CSRF checks on every form, rate limits, a strict CSP with no scripts, uploads re-encoded to WebP (strips EXIF and anything hidden), ownership checks on every edit.

## Run locally

1. Create `secrets.json` next to this README (it is git-ignored):

   ```json
   {
     "ConnectionStrings:DefaultConnection": "Host=aws-1-eu-west-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<password>;SSL Mode=Require",
     "Admin:Email": "you@example.com"
   }
   ```

2. Create the tables: `dotnet ef database update --project Escape-room`
3. Run the `https` profile in Visual Studio (or `dotnet run --project Escape-room --launch-profile https`).
4. Register with the `Admin:Email` address and restart the site: that account becomes the admin. Nobody can become admin through the site itself.

Tests: `dotnet test`

## Settings

| Setting | Required | What it does |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | yes | PostgreSQL connection string (Supabase: use the Session pooler) |
| `Admin:Email` | no | Account that gets the Admin role at startup |
| `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password`, `Smtp:From` | no | Email for account confirmation and password reset. When set, new accounts must confirm their email |
| `Proxy:Trusted` | on hosting | `true` behind a hosting proxy (Render, Railway): trusts its X-Forwarded headers for HTTPS and client IPs |

Locally they go into `secrets.json`. On a host, use environment variables with `__` instead of `:`, for example `ConnectionStrings__DefaultConnection`.

## Deploy (Docker, e.g. Render)

1. Apply migrations to the database once from your machine: `dotnet ef database update --project Escape-room`
2. Create a Web Service from this repository; it builds the `Dockerfile` in the root.
3. Set the environment variables from the table above (`Proxy__Trusted` is already set in the image).
4. Health check path: `/health`

Pictures and login keys are stored in the database, so redeploys don't lose them.
