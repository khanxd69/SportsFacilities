# Hosting and recovering the Sports Facilities app

The web service is one ASP.NET Core 10 MVC application. Its Dockerfile builds the Sass and JavaScript, then publishes Razor views and local sport photography. PostgreSQL holds the business records. Uploaded identity and medical documents are separate files under `/app/App_Data/uploads`. ASP.NET Data Protection keys protect sign-in and temporary form cookies.

## Run a fresh local demo

With Docker Desktop running, execute `./scripts/start-demo.sh` in the checkout. The app is available at http://localhost:18080 on this machine. The script generates random passwords in the private, ignored `.sports-demo.env` file. A dedicated Compose project stores the database, document uploads and cookie keys across restarts.

| Sign-in page | Email | Password entry in .sports-demo.env |
| --- | --- | --- |
| /Account/Login | officer@example.test or civilian@example.test | SPORTS_CUSTOMER_PASSWORD |
| /Account/AdminLogin | admin@example.test | SPORTS_ADMIN_PASSWORD |
| /Account/AdminLogin | chief@example.test | SPORTS_CHIEF_PASSWORD |
| /Account/AdminLogin | staff@example.test | SPORTS_STAFF_PASSWORD |

The officer has a paid gymnasium membership, a family card and an upcoming badminton booking awaiting simulated payment. The civilian has an upcoming cash booking recorded by staff. The Chief oversees the two gymnasium-plan facilities and the staff member has badminton access and an attendance entry. Admins change their initial password on first sign-in. Dates are relative to the first run. Restarting preserves edits and existing passwords.

To stop the demo, run `docker compose --env-file .sports-demo.env -p sports-local-demo -f compose.yaml -f compose.demo.yaml stop`. Run the start script to resume. For a new hosted demo, set the SPORTS_DEMO_ENABLED flag and the credentials from the table to newly generated values in the destination environment before first start. The optional sample seeder skips databases that already have customers, Chiefs or staff.

## Project status

The three facilities are Gymnasium, Squash & Outdoor Sports and Golf. Customers register as CPO / Sailor, Officer or Civilian. They can browse listings, select time slots, book and cancel, apply for memberships with documents, and add eligible family members. Golf offers a membership flow. The booking UI focuses on the gymnasium and outdoor listings.

S/O Sports oversees facilities, creates Chiefs, and views cross-facility attendance, revenue and audit logs. A Chief reviews applications and documents, manages listing schedules and pricing, and assigns staff. Staff check in and out, search members and record offline cash bookings on assigned listings. Online payment status and membership activation are implemented with a simulated gateway. Delivery of email and password recovery still need production integrations.

The current code is the reference for deployment. Older planning documents use earlier role names, some progress notes describe external images that are now served locally, and the Railway admin guide contains development credentials. Run `./scripts/check-bookings.sh` with Docker and the .NET 10 SDK to exercise sample-data initialization, schedule changes, and final-place contention against a fresh, disposable PostgreSQL instance.

## Other managed platforms

Vercel's beta Container runtime accepts a root Dockerfile on all plans. Set the project root to the repository root, select Container and set PORT=8080. A production move also needs external PostgreSQL, a private durable store for the document bytes, and a shared Data Protection key store. The present document service uses local file APIs. Adapt both saving and authenticated downloads, import old files preserving their stored paths, and test the 5 MiB upload flow against the platform's request size limit. Direct-to-private-storage uploads can avoid sending the whole file through a function. [Vercel Container Runtime](https://vercel.com/docs/functions/runtimes/container) and [function limits](https://vercel.com/docs/functions/limitations)

Cloudflare Containers can run the image behind a Worker. The Workers Paid plan starts at $5/month and adds usage charges beyond its allowances. Budget for PostgreSQL and use durable storage such as a private R2 bucket for documents. [Cloudflare Containers pricing](https://developers.cloudflare.com/containers/platform/pricing/)

## Recover Railway first

Check both services in the original Railway project now. Trial volumes have a 30-day retention window after credit expiry. Identify the PostgreSQL volume, the web upload volume or surviving web instance, and any backups. If access is suspended, ask Railway about recovery before changing the services. A private Railway hostname in the local .env is useful only inside that project's private network. [Railway trial retention](https://docs.railway.com/pricing/free-plan)

1. Pause writes to the old site for the final copy. From a trusted machine with PostgreSQL client tools matching the source major version or newer, use the public TCP connection details from Railway's database Connect panel. Put the host, port, username, and database into a local libpq service entry named `sports_source` and its password in a mode-0600 `.pgpass`. Use TLS for the external connection.
2. In a private backup directory outside the checkout, run `umask 077`, then `pg_dump --dbname=service=sports_source --format=custom --file=sports.dump`. Verify the exit status and run `pg_restore --list sports.dump`.
3. Export the contents of the web service's upload directory, preserving the application-ID directories and their filenames. Use the mounted volume if the old container has been retired. Save file counts and checksums. If there was no upload volume or surviving container, look for a separate backup. Rows in the Documents table cannot reconstruct the file bytes.
4. Keep a copy of both exports off the destination host. Restore into an empty target first. Compare source and target counts for Users, AdminAccounts, MembershipApplications, Memberships, Bookings, Payments and Documents. Compare the upload file checksums and verify that each Documents.StoredPath resolves to a file with its recorded FileSizeBytes.
5. Before exposing restored accounts, replace any credentials matching the old demo accounts, including Chief and Staff. Use a private staging instance and each account's change-password flow, or an administrator-assisted reset. The earlier Railway admin SQL installed known credentials. The updated app limits demo seeding to Development. A first-admin bootstrap cannot rotate existing accounts.

## Option A · Managed hosting on Render

Create a PostgreSQL database and a Docker web service in the same region. For an ongoing installation with uploads, select paid compute, a persistent disk and a lasting database plan. Confirm the total in the dashboard before provisioning. [Render hosting](https://render.com/hosting/docker) and [Render Postgres](https://render.com/hosting/postgresql)

- Restore the export into the new empty database before starting the web service. With a local libpq service entry for the destination, run `pg_restore --dbname=service=sports_target --single-transaction --no-owner --no-acl sports.dump`.
- Deploy this updated checkout using the repository root and its Dockerfile. Set `ASPNETCORE_ENVIRONMENT=Production`, `TZ=Asia/Karachi` and `ConnectionStrings__DefaultConnection` to an Npgsql connection string using the new database credentials and provider TLS settings. The key takes the form `Host=...;Port=5432;Database=...;Username=...;Password=...`. The Railway DATABASE_URL variable is unused.
- Mount the persistent disk at `/app/App_Data`. Restore the upload tree beneath `uploads/`. Set `DataProtection__KeyDirectory=/app/App_Data/keys` so cookies survive redeploys.
- Keep the site restricted during validation. Verify an existing login, an old booking and an authorized download. Verify a newly uploaded test document survives a redeploy before directing customers there.

## Option B · Self-host on an Oracle Always Free VM

Create an Always Free-eligible Ubuntu Ampere A1 VM in your home region, within the free compute and disk allowance shown in the console. Capacity varies and Oracle can reclaim idle VMs. Keep off-VM backups. Install Docker Engine with Compose, point a DNS A record to the VM's public IP, allow inbound TCP 80 and 443 at the cloud and host firewalls, and restrict SSH to your management address. [Oracle Free Tier](https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier_topic-Always_Free_Resources.htm) and [Docker for Ubuntu](https://docs.docker.com/engine/install/ubuntu/)

Transfer this updated checkout to the VM, excluding .env, .git, bin, obj, node_modules and backup files. Run these commands in its root. Use a new private config outside the checkout. Replace the sample hostname with your DNS name.

```sh
umask 077
mkdir -p "$HOME/.config/sports"
SPORTS_CONFIG="$HOME/.config/sports/production.env"
# First install only. Refuse to replace an existing database password.
(set -C; {
  echo 'SITE_HOST=sports.example.org'
  echo "SPORTS_DB_PASSWORD=$(openssl rand -hex 32)"
} > "$SPORTS_CONFIG")
sports() { docker compose --env-file "$SPORTS_CONFIG" -p sports "$@"; }
sports up -d --wait db
```

Restore into this fresh database before running the application. Use a destination PostgreSQL version compatible with the source. The Compose file uses PostgreSQL 18.

```sh
sports exec -T db pg_restore -U sports -d sports --single-transaction --no-owner --no-acl < /private/backup/sports.dump
sports build web
sports create web
sports cp /private/backup/uploads/. web:/app/App_Data/uploads/
sports up -d web
```

For an entirely new installation only, set `SPORTS_ADMIN_EMAIL` and a randomly generated `SPORTS_ADMIN_PASSWORD` of at least 16 characters in the private config before starting web. On first sign-in at `/Account/AdminLogin`, change the password. Remove the two bootstrap values and recreate web. A restored S/O Sports signs in with their existing credentials.

Complete the data checks above, then run `sports up -d proxy`. Caddy obtains HTTPS for the configured hostname. Check the landing page, facility discovery, login and an authorized document download. The named volumes hold PostgreSQL, documents, cookie keys and TLS state across application replacements. Keep regular encrypted database dumps, upload backups and key backups outside the VM, and test restoring them. Removing Compose volumes destroys their data.

## What to build after migration

1. Complete account recovery and email verification. ForgotPassword currently displays a confirmation without issuing a reset token. The prototype displays generated credentials on confirmation pages.
2. Extend the shared booking transaction with membership eligibility and member pricing. Today an online booking reserves capacity immediately, starts payment separately and uses the non-member price. Decide how long an unpaid reservation should hold capacity.
3. Integrate a payment provider with signed, idempotent callbacks. Confirm the real tariff schedule before using the six-month revenue report operationally.
4. Add PostgreSQL integration tests for the last available slot, a disabled slot, payment retries, document ownership and facility-scoped staff permissions. Exercise a migration restore with an actual historical backup.
