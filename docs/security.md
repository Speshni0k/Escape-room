# Security

## Accounts

- Passwords: at least 8 characters with an uppercase and a lowercase Latin letter, a digit and a symbol, stored as ASP.NET Identity hashes. The register and reset forms list these rules and the browser checks them before sending (`PasswordRules`); the server checks them again.
- After 5 wrong passwords the account is locked for 15 minutes. Identity's own login page doesn't do this, so `LockoutSignInManager` forces it.
- Every failed login shows the same message, so the form can't be used to find out which emails are registered.
- Email confirmation and password reset by link (when SMTP is set up). Using a reset link also confirms the email.
- Optional two-factor sign-in with an authenticator app. The QR code is drawn on the server.
- Role changes and "log out everywhere" take effect within 5 minutes.
- The Admin role is only given at startup to the `Admin:Email` account. Nobody can become admin through the site.

## Requests

- Every page requires login unless marked otherwise. Every form has a CSRF token.
- Cookies use the `__Host-` prefix, `Secure`, `HttpOnly` (sign-in) and `SameSite`.
- Rate limits: 60 form posts a minute per IP, and 30 uploads or created items per 10 minutes per account.
- Headers: a strict Content Security Policy (`script-src 'none'`), `X-Frame-Options: DENY`, `nosniff`, `no-referrer`, `Cross-Origin-Resource-Policy: same-origin`, and HSTS for one year (`SecurityHeadersMiddleware`, `Program.cs`).
- `X-Forwarded-*` headers are only trusted when `Proxy:Trusted` is on, so nobody can fake their IP to dodge rate limits.

## Content

- Studio actions check that the quest, room, zone or item belongs to the current player.
- Hidden or unpublished quests are only visible to their author and moderators (`QuestAccess`).
- Uploaded pictures are re-encoded (EXIF and GPS removed, size limits, decompression bombs refused).
- Picture links are downloaded by the server with SSRF protection. Only https on port 443 is allowed, private, loopback, link-local and cloud-metadata addresses are blocked (`NetworkGuard`), with a 10-second timeout, 5 MB limit and at most 3 redirects.

## Data

- The database role that the site uses owns only its own tables, and Row Level Security is on for all of them.
- Cookie encryption keys are stored in the database, so restarts don't log players out.
- Emails are sent as plain text with link tracking off, so links can't be rewritten.

## Checking it

- [Mozilla HTTP Observatory](https://developer.mozilla.org/en-US/observatory/analyze?host=escape-room-1lzd.onrender.com): A+, 12 of 12 tests (December 2026).
- `dotnet list Escape-room/Escape-room.csproj package --vulnerable --include-transitive`: no known vulnerable packages.
- GitHub (repository Security tab): Dependabot alerts and security updates, CodeQL code scanning, secret scanning with push protection.
- Supabase → Advisors → Security Advisor. "RLS enabled, no policy" is expected: only the site's own role may use the tables.
- [OWASP ZAP](https://www.zaproxy.org/) passive scan of your own deployment: `docker run --rm -t ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t https://<your-site>`
