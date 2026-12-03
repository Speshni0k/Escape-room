# Escape Room

Online escape rooms built by players. Upload a picture of a room, mark clickable objects on it and turn them into clues, locks, riddles, levers and hidden items. Others play against the clock and compete on the leaderboard.

ASP.NET Core MVC (.NET 10), PostgreSQL (Supabase), no JavaScript.

## What's inside

- **Studio**: every player builds their own quests: rooms, zones, items, combinations, close-up pictures.
- **Zone types**: clue, item, exit, code lock, riddle (text answer), multiple choice, steps in the right order, switches. Zones can require an item and use it up.
- **Game**: clicking the scene, inventory with examine and combine, hints with a time penalty, going back to earlier rooms, countdown, results, leaderboard, 1-5 star ratings.
- **Moderation** (Admin role): reports, hiding quests, banning and deleting accounts.
- **Security**: 8+ character passwords, lockout after 5 failed logins, `__Host-` cookies, CSRF checks on every form, rate limits, a strict CSP with no scripts, uploads re-encoded to WebP (strips EXIF and anything hidden), ownership checks on every edit.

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

## Run in Docker on your computer

The site only works over HTTPS (its cookies require it), so the container uses the same trusted development certificate as Visual Studio.

1. Export the certificate once: `dotnet dev-certs https -ep certs/escape-room.pfx -p <any-password>`
2. Create `.env` next to this README (git-ignored):

   ```
   ConnectionStrings__DefaultConnection=Host=...;Password=...;SSL Mode=Require
   Admin__Email=you@example.com
   CERT_PASSWORD=<the password from step 1>
   ```

3. `docker compose up -d --build` and open https://localhost:8443. In Docker Desktop it shows up as **escape-room** with the container **escape-room-web**.
4. After changing code, run `docker compose up -d --build` again. Stop it with `docker compose down`.

## Email (optional)

Without email the site works fully, except that nobody can reset a forgotten password. To turn email on, take SMTP details from any mail service, for example:

- **Brevo** (free, 300 emails a day): Settings → SMTP & API gives the host `smtp-relay.brevo.com`, port 587 (use 2525 on Render's free plan, which blocks 587), a login and an SMTP key. Add your sender address under Senders.
- **Gmail**: host `smtp.gmail.com`, port 587, your address as the user and an [app password](https://myaccount.google.com/apppasswords) (needs 2-step verification).

Put them into `secrets.json` (or `.env` / hosting variables with `__`):

```json
"Smtp:Host": "smtp-relay.brevo.com",
"Smtp:Port": 587,
"Smtp:User": "your-login",
"Smtp:Password": "your-smtp-key",
"Smtp:From": "no-reply@your-domain"
```

Once set, new players get an email with a link they must click before they can log in, and "Forgot your password?" sends a reset link.

## Settings

| Setting | Required | What it does |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | yes | PostgreSQL connection string (Supabase: use the Session pooler) |
| `Admin:Email` | no | Account that gets the Admin role at startup |
| `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password`, `Smtp:From` | no | Email for account confirmation and password reset. When set, new accounts must confirm their email |
| `Proxy:Trusted` | on hosting | `true` behind a hosting proxy (Render, Railway): trusts its X-Forwarded headers for HTTPS and client IPs |

Locally they go into `secrets.json`. On a host, use environment variables with `__` instead of `:`, for example `ConnectionStrings__DefaultConnection`.

## Deploy on Render

1. Apply migrations to the database once from your machine: `dotnet ef database update --project Escape-room`
2. In Render: **New → Blueprint**, pick this repository. It reads `render.yaml` (Docker, free plan, Frankfurt, health check `/health`).
3. Render asks for the secret values (connection string, admin email, SMTP login, key and sender). Everything else is already in `render.yaml` and the `Dockerfile`.
4. Every push to `master` redeploys. The free plan sleeps after 15 minutes without visitors; the first visit after that takes about a minute.

Pictures and login keys are stored in the database, so redeploys don't lose them.
