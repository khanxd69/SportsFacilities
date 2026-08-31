# Railway Deployment — Build & Environment Configuration

This doc covers containerizing the app for Railway and the environment variables
Railway must inject. The one-time bootstrap **admin account** SQL lives in
`RAILWAY-ADMIN-SETUP.md` — do that after the first successful deploy so
`db.Database.Migrate()` has created the schema.

---

## How the image is built

The `Dockerfile` at the repo root is multi-stage:

1. **`nodebuild`** (`node:20-alpine`) — runs `npm ci` then `npm run build`
   (Sass + esbuild), regenerating `wwwroot/dist/css/site.css` and
   `wwwroot/dist/js/site.js` inside the image. `wwwroot/dist/` is git-ignored,
   so this step is required — stale local builds are never shipped.
2. **`build`** (`mcr.microsoft.com/dotnet/sdk:10.0`) — copies the compiled
   frontend assets into `wwwroot/dist`, restores, and runs `dotnet publish
   -c Release`. The .NET 10 `MapStaticAssets`/`WithStaticAssets` pipeline
   embeds the `wwwroot` assets into the published static-asset manifest.
3. **`final`** (`mcr.microsoft.com/dotnet/aspnet:10.0`) — runs
   `dotnet SportsFacilities.Web.dll --urls http://+:$PORT`.

Only project‑relative paths are used; no local Windows dev paths
(`D:\Amaar\`, `D:\ammarsports\`) ever reach the image. Production DB
credentials never live in the Dockerfile or source — they come from Railway
env vars only.

### Local build test (optional, Docker required)

```bash
docker build -t sportsfacilities .
docker run --rm -it --env PORT=8080 -p 8080:8080 sportsfacilities
```

Point it at a scratch Postgres (never production) before first run.

---

## Railway setup

1. Create a Railway project.
2. Add a **PostgreSQL** service.
3. Add a **Dockerfile** service (Railway detects `Dockerfile` at the repo
   root). Connect your git repo and source the branch/branch commit.
4. Reference the Postgres instance from the app service (Railway wires the
   connection string below automatically).

### Required environment variables (app service)

| Key | Value | Notes |
|-----|-------|-------|
| `ConnectionStrings__DefaultConnection` | `<the Postgres connection string>` | `__` maps to the nested `ConnectionStrings:DefaultConnection` key read in `Program.cs:17`. |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Already the default in the Dockerfile; override not required. |

The connection string should use the Postgres service variable (e.g.
`DATABASE_PRIVATE_URL` or `DATABASE_PUBLIC_URL`). It must include the host,
port, database name, user, and password. Never commit it to the repo.

### Port

The runtime `CMD` binds to the `PORT` variable Railway injects
(`http://+:$PORT`). Railway forwards public HTTPS to this port. No port is
hard‑coded in the Dockerfile — the local-dev port `5026` is dev-only and
irrelevant to Railway.

### HTTPS / redirects

`UseHttpsRedirection()` in `Program.cs` is left as-is. Railway terminates TLS
at the platform edge and forwards plain HTTP to the container, so no redirect
loop occurs. No forwarded-headers middleware change was needed for the app to
serve correctly behind Railway's proxy.

---

## Persistent data on Railway

- **Database**: ephemeral by default — use Railway's PostgreSQL service, which
  persists independently of the app container.
- **Uploaded membership documents** (`App_Data/uploads/`): written to the app
  container's local filesystem, so they are lost on restart unless persisted.
  If upload persistence matters in production, mount a Railway volume at
  `/app/App_Data/uploads` (the container `WORKDIR` is `/app`). The build
  excludes these from the image via `.dockerignore`.

---

## First-deploy checklist

1. Deploy once so `db.Database.Migrate()` creates all tables.
2. Run the bootstrap admin INSERTs in `RAILWAY-ADMIN-SETUP.md`.
3. Log in with the bootstrap credentials and verify the app works.
4. If you enable volume persistence for uploads, do it before shipping real
   member documents.
