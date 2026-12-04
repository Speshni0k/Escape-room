# Database setup

The site uses PostgreSQL on [Supabase](https://supabase.com). Keep the database in the **same region as the web host** (both in Frankfurt, `eu-central-1`): every page makes several database calls, and a database in another country adds 20–30 ms to each one.

## Connecting

- Use the **Session pooler** connection (`aws-0-<region>.pooler.supabase.com`, port 5432). It works over IPv4, which most hosts need.
- The user name has the form `<role>.<project-ref>`.
- Add `SSL Mode=Require`. The app turns GSS encryption off itself, because Supabase doesn't use it.

## The app's own database role

The site connects as its own role (`escape_app`), not as `postgres`. It owns every table in `public`, so it can use them freely. The Supabase API roles (`anon`, `authenticated`) get no access, and **Row Level Security is on for all tables** as an extra lock.

To create the role without sending its password anywhere, generate a SCRAM-SHA-256 verifier locally and pass only that:

```sql
CREATE ROLE escape_app LOGIN PASSWORD 'SCRAM-SHA-256$4096:<salt>$<stored-key>:<server-key>';
GRANT USAGE, CREATE ON SCHEMA public TO escape_app;
```

## Creating the tables

```
dotnet ef database update --project Escape-room
```

Run it with the connection string of the target database in `secrets.json`. After adding a new table, enable RLS on it as well:

```sql
ALTER TABLE "NewTable" ENABLE ROW LEVEL SECURITY;
```

## What's stored where

Everything is in the database: accounts, quests, runs, ratings, reports, **pictures** (`Images`) and the **cookie encryption keys** (`DataProtectionKeys`). Redeploys and restarts don't lose anything, and the web server keeps no files.

## Moving to another project or region

With Docker you don't need Postgres tools installed:

```
docker run --rm --env-file old.env -v "<folder>:/w" postgres:17 pg_dump -n public --no-owner --no-privileges -Fc -f /w/escape.dump
docker run --rm -v "<folder>:/w" postgres:17 pg_restore -l /w/escape.dump > restore.list   # then remove the "SCHEMA - public" line
docker run --rm -e PGPASSWORD=... -e PGSSLMODE=require -v "<folder>:/w" postgres:17 pg_restore --no-owner --no-privileges --single-transaction -L /w/restore.list -h <pooler-host> -U escape_app.<project-ref> -d postgres /w/escape.dump
```

`old.env` holds `PGHOST`, `PGPORT`, `PGUSER`, `PGPASSWORD`, `PGDATABASE` and `PGSSLMODE=require` of the old database. Compare the row count of every table afterwards, then point the site at the new connection string.
