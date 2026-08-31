# Railway PostgreSQL — Bootstrap Admin Accounts Setup

## Overview

The three bootstrap admin accounts must be inserted **once** into the Railway
PostgreSQL database using the SQL below. The application does **not** create,
reset, or re-hash these accounts on startup — the `SeedDefaultSoSports` seeder
is intentionally excluded from the production startup pipeline.

After insertion, the accounts authenticate normally via the existing
`PasswordHasher<AdminAccount>` verification.

---

## Setup Steps

### Step 1: Open Railway Database Query Interface

1. Go to [Railway Dashboard](https://railway.app/dashboard).
2. Select your project.
3. Click on the **PostgreSQL** service.
4. Go to the **Data** tab or **Query** tab.
5. Use the built-in query editor, or connect with a PostgreSQL client using the
   connection string from your service variables (`DATABASE_PRIVATE_URL` or
   `DATABASE_PUBLIC_URL`).

### Step 2: Verify the AdminAccounts Table Exists

```sql
SELECT table_name
FROM information_schema.tables
WHERE table_schema = 'public' AND table_name = 'AdminAccounts';
```

If no rows are returned, deploy the application once — `db.Database.Migrate()`
in `Program.cs` will create all required tables.

### Step 3: Insert Bootstrap Admin Accounts

Run this **once**:

```sql
INSERT INTO "AdminAccounts" ("FullName", "Email", "Role", "PasswordHash", "MustChangePassword", "ChiefAdminId", "CreatedAt")
VALUES
  ('Default S/O Sports', 'sosports@example.com', 0,
   'AQAAAAIAAYagAAAAEF3JHn2m+prIqRhjiYXTxk0cq//GpG2Akuu0ctwMwC9SvpzM7jpGY+XVBLG8GhM7tQ==',
   false, NULL, NOW()),
  ('Default Chief', 'chief@example.com', 1,
   'AQAAAAIAAYagAAAAEKSsH7l+SyiVXlTKxRSCY5fuiFgIUIbKJT+aIXpxizOKpTzm06ALKfWYXxBEkWYWHw==',
   false, NULL, NOW()),
  ('Default Staff', 'staff@example.com', 2,
   'AQAAAAIAAYagAAAAENEG5nNZq7MH1DUSL/wMPfnRm15HR1IO+Fw6lr7bHuY3b1Tzl0C8anQx/NimU1LeMA==',
   false, NULL, NOW());
```

If the accounts already exist (e.g., you re-run accidentally), the INSERT will
fail due to the unique email index. This is expected — the accounts are
one-time inserts.

### Step 4: Verify Insertion

```sql
SELECT "Id", "FullName", "Email", "Role", "MustChangePassword"
FROM "AdminAccounts";
```

Expected output:

| Id | FullName | Email | Role | MustChangePassword |
|----|----------|-------|------|--------------------|
| 1 | Default S/O Sports | sosports@example.com | 0 | false |
| 2 | Default Chief | chief@example.com | 1 | false |
| 3 | Default Staff | staff@example.com | 2 | false |

### Step 5: Login Credentials

| Role | Email | Password |
|------|-------|----------|
| S/O Sports | sosports@example.com | SoSports@123 |
| Chief | chief@example.com | Chief@123 |
| Staff | staff@example.com | Staff@123 |

---

## Password Hash Details

The `PasswordHash` values above were generated using:

```csharp
new PasswordHasher<AdminAccount>().HashPassword(admin, plaintextPassword)
```

This is the same `PasswordHasher<AdminAccount>` registered in `Program.cs` and
used throughout the application for admin authentication.

**CRITICAL:** Never insert plaintext passwords into the `PasswordHash` column.
The values above are PBKDF2 hashes (128-bit salt, 256-bit subkey, 100,000
iterations) produced by the standard ASP.NET Core `PasswordHasher<T>`.

---

## Schema Reference

The `AdminAccounts` table (verified against EF Core migrations):

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| Id | integer | no | Primary key, auto-increment |
| FullName | text | no | |
| Email | text | no | Unique index |
| Role | integer | no | 0=SoSports, 1=Chief, 2=Staff |
| PasswordHash | text | no | PBKDF2 hash from PasswordHasher |
| MustChangePassword | boolean | no | Set to false for bootstrap accounts |
| ChiefAdminId | integer | yes | FK to AdminAccounts (NULL for bootstrap) |
| CreatedAt | timestamp with time zone | no | |

---

## What Happens After Insertion

1. Application starts → `db.Database.Migrate()` ensures schema exists.
2. Seeders for facilities, listings, time slots, pricing, and membership plans
   run (idempotent — skip if data already exists).
3. `SeedDemoRelationships` runs — if the Chief and Staff accounts exist, it
   wires up the Staff→Chief relationship and assigns facilities. If they don't
   exist yet (SQL not yet run), it silently skips.
4. Admins log in using the credentials above.
5. The three bootstrap passwords are **never** reset or re-hashed by the
   application. They remain as inserted until an admin explicitly changes them
   via the Change Password UI.

---

## Admin Hierarchy After Setup

```
S/O Sports (sosports@example.com)
    ├── Create Chief (via admin UI)
    ├── Allocate facility to Chief
    └── Existing admin functionality

Chief (chief@example.com)
    └── Create Staff (via admin UI)

Staff (staff@example.com)
    └── Existing staff functionality
```

The three bootstrap accounts are the entry points. Use the admin UI to create
additional accounts as needed.
