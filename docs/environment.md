# Environment

## Settings

| Setting | Required | What it does |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | yes | PostgreSQL connection string (Supabase Session pooler) |
| `Admin:Email` | no | Account that gets the Admin role at startup. Register it first, then restart |
| `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password`, `Smtp:From` | no | Email for account confirmation and password reset. When set, new accounts must confirm their email |
| `Proxy:Trusted` | on hosting | `true` behind a hosting proxy: trusts its `X-Forwarded-*` headers for HTTPS and client IPs. The `Dockerfile` already sets it |

## Locally: `secrets.json`

Secrets go into `secrets.json` **next to the main README** (not in `%APPDATA%\UserSecrets`). It is git-ignored. Example with fake values:

```json
{
  "ConnectionStrings:DefaultConnection": "Host=aws-0-eu-central-1.pooler.supabase.com;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<password>;SSL Mode=Require",
  "Admin:Email": "you@example.com",
  "Smtp:Host": "smtp-relay.brevo.com",
  "Smtp:Port": 587,
  "Smtp:User": "your-login",
  "Smtp:Password": "your-smtp-key",
  "Smtp:From": "no-reply@your-domain"
}
```

## On the host

Use environment variables with `__` instead of `:`, for example `ConnectionStrings__DefaultConnection`. On Render, the secret ones are set once in the dashboard (they're marked `sync: false` in `render.yaml`), and the rest come from `render.yaml`.

## Never commit

`secrets.json`, `.env`, `certs/`, `App_Data/`, or any other file with a password or key. Connection strings and SMTP keys only ever live in git-ignored files or in the host's settings.
