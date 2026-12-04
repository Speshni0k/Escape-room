# Deployment

The site runs on [Render](https://render.com) (free plan, Frankfurt), built from the `Dockerfile`. Render has no native .NET runtime, so the Dockerfile is what makes deployment possible.

## Files that matter

| File | Why it's needed |
|---|---|
| `Dockerfile` | Builds and runs the site. Listens on port 8080 and sets `Proxy__Trusted=true` |
| `.dockerignore` | Keeps `bin`, `obj`, tests and `secrets.json` out of the build |
| `render.yaml` | Render Blueprint: region, health check `/health`, auto-deploy, SMTP host and port, and the list of secret variables |

## First deploy

1. Create the tables in the database once from your machine (see [Database setup](database-setup.md)).
2. In Render: **New → Blueprint**, pick this repository.
3. Enter the secret values Render asks for: connection string, admin email, SMTP login, key and sender.

Every push to `master` redeploys automatically.

## Changing a secret

After editing a variable in **Environment**, choose **Save, rebuild, and deploy**. "Save only" stores the value but keeps the running site on the old one until the next deploy. If you already pressed it, use **Manual Deploy → Deploy latest commit**.

If a new value breaks startup (for example a wrong connection string), the deploy fails and Render keeps the previous version running. Check **Events** and **Logs**.

## Email on the free plan

Render's free plan blocks outgoing SMTP on ports 25, 465 and 587. Brevo also accepts mail on **2525**, which is why `render.yaml` sets `Smtp__Port` to 2525. Locally, 587 works fine.

## Free plan limits

- The service sleeps after 15 minutes without visitors. The first visit after that takes 30–60 seconds.
- CPU is small, so a click occasionally takes a little longer.

## Running the container yourself

```
docker build -t escape-room .
docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="Host=...;Password=...;SSL Mode=Require" escape-room
```

The site's cookies require HTTPS, so behind plain HTTP you can look at pages, but you can't log in. For local development use `dotnet run` (see the main README) instead.
