# Progress Log — Resume-Here Doc

Last updated: 2026-08-13 (night). Read this first in any new session before touching code.

## What this is
Sports Facilities Management & Booking Platform. Full spec in `Dev-Docs/` (56-section markdown, PlantUML diagrams, architecture-checkpoint.md with the 16-phase plan). Stack: ASP.NET Core MVC (.NET 10) + Bootstrap 5 (npm/Sass/esbuild pipeline) + PostgreSQL (native install, EF Core). Project lives at `src/SportsFacilities.Web`.

## Status: ~75% feature-complete, ~15-20% visually designed
Phases 1-9 of 16 done, plus the full Head of Sports → Chief → Staff admin hierarchy (originally split across Phases 11-13, built out of order because it was the actual unblocking dependency chain — see "Deviation from phase order"), a real Audit Trail, and a real Head of Sports dashboard with system-wide stats/views. All of it **verified live in-browser**, not just code-reviewed. Only the real online-payment-gateway half of Phase 10 remains explicitly deferred by the user — cash payments are real. **Next planned work is a visual/design pass, not new backend features** (see roadmap below) — that plan hasn't started yet as of this update.

## What's built
- **Auth**: real cookie auth, hashed passwords, student/outsider signup with system-generated credentials (mock email — logged to console), customer + admin login, forced password-change flow for new admin accounts (`AccountController.ChangePassword`), `CustomerOnly`/`AdminOnly`/`HeadOfSportsOnly`/`ChiefOnly`/`StaffOnly` authorization policies.
- **Design system**: Tag Helpers in `TagHelpers/` (`sf-button`, `sf-card`, `sf-input`, `sf-select`, `sf-modal`, `sf-status-badge`) + layout partials in `Views/Shared/` (`_Navbar`, `_Footer`, `_CustomerSidebar`, `_AdminSidebar`, `_CustomerLayout`, `_AdminLayout`). **These ~10 files are the highest-leverage redesign target** — every page consumes them.
- **Landing page, Facilities discovery, Booking** (date/slot/capacity/price, 24h cancellation, Golf excluded per spec), **Membership** (plan discovery, real file upload for documents, eligibility rules), **Family Membership** (add/view, Bachelor/Master only).
- **Admin hierarchy (real, not simulated), full chain**:
  - Head of Sports creates Chief accounts (`HeadOfSportsController`) — temp credentials + forced password change.
  - Chief reviews membership applications end-to-end (`ChiefController`) — verify documents → Approve (activates a real Membership with a generated `MEM-XXXXXX` code) or Reject with a reason.
  - Chief creates Staff accounts and assigns them specific listings (`ChiefController.CreateStaff`/`AssignListings`, `StaffListingPermission`).
  - Staff dashboard shows only assigned listings + today's bookings on them; Staff can search members and create an **offline booking with a real Cash payment record** (`StaffController`, new `Payment` entity — Cash only, Online still has no gateway).
- **Audit Trail** (`AuditLog` entity, `AuditService.LogAsync`): logs Chief/Staff creation, listing assignment, document verification, application approve/reject, offline cash bookings, and customer booking cancellations. Head of Sports has a real, filterable viewer (`/HeadOfSports/AuditLogs`). Only covers actions performed *after* this was added — nothing retroactive.
- **Head of Sports dashboard** (`/HeadOfSports`): real stats (total members, active memberships, pending applications, this month's bookings/revenue, facility usage, category distribution, upcoming bookings) plus system-wide Members (searchable), Memberships, Bookings (filterable by status), and Applications overview. Revenue is derived from `Booking.Price`/`MembershipPlan.BasePrice` directly, not summed from `Payment` (which only has Staff cash entries so far) — numbers cross-checked exactly against known test data during verification.
- **Chief listing management** (`ChiefController.Listings`/`EditListing`): capacity, active/inactive status, and per-category pricing, scoped to the Chief's own facility. Pricing edits insert new `Pricing` rows rather than mutating old ones, so new bookings get the new price while already-made bookings keep their original locked-in price — verified live (changed Badminton's price and capacity, confirmed the customer page updated immediately while an existing booking's price stayed unchanged).

## Deviation from phase order
The original phase table lists Staff (11) → Chief (12) → Head of Sports (13), but the real dependency runs the other way: Head of Sports creates Chiefs (§36), Chiefs create Staff (§37). Built bottom-up from what already existed (Head of Sports, seeded at startup) instead of following the table literally. All three admin roles are now real and connected end-to-end.

## Known placeholders (flagged intentionally, not bugs)
- Booking/membership pricing are fabricated round numbers (PKR 500 / 5000 / 8000) — no real prices exist anywhere in the source docs.
- Approval activates the Membership immediately with no online payment step — real gateway integration is still deferred by the user (cash is real now, online isn't).
- Golf Membership restricted to Master Student; Golf has no booking at all — both per spec.
- `/StyleGuide` route is a dev component reference page, not a real feature.
- Chief-facility-to-membership-type mapping is a [REC] interpretation (see `ChiefController` comments) — Gymnasium Membership spans 2 facilities, spec doesn't name a single reviewing Chief if they have different people assigned.
- Self-service (customer) bookings/memberships still have no Payment row — only Staff-recorded cash transactions do. Not backfilled for old data.

## Test accounts (local dev DB)
- Head of Sports: `head@example.com`
- Chief (Gymnasium facility): `bilal.ahmed@example.com`
- Staff (assigned to Badminton + Gym only): `sara.malik@example.com`
- Bachelor Student: `ayesha.khan@example.com` — Active Gymnasium membership (`MEM-000001`) with one family member, plus a Staff-recorded Badminton booking.
- Outsider: `test.outsider@example.com` — Active Gymnasium membership (`MEM-000002`), approved via the real Chief workflow.
- Passwords for the above changed mid-session and aren't repeated here — cheapest path is registering fresh test accounts (30 seconds) or resetting the local DB and re-seeding, which prints fresh Head of Sports credentials to the console on first run (search for `[DEV SEED]`).

## To run locally
```
cd src/SportsFacilities.Web
npm run build          # compiles Bootstrap/Sass/JS to wwwroot/dist
dotnet watch run        # hot-reloads Razor/CSS — use this over `dotnet run` for a design pass
```
PostgreSQL must be running locally; connection string lives in `dotnet user-secrets`, not in any tracked file.

## Git state
Two commits on `master`: `1ae3fa5` (Phase 1 scaffold) and `1a15b41` (Phases 2-8). Everything since — Phase 9 (family membership) and the full admin hierarchy (Head of Sports/Chief/Staff) — is **uncommitted**, intentionally: user wants to keep working and commit once done for the session, not after each slice.

## Recommended plan for the redesign day (not started yet)
1. Load a design-taste skill (`hallmark`, `design-taste-frontend`, or `high-end-visual-design`) before starting.
2. Redesign the ~10 shared component/layout files first (design tokens in `site.scss`, then the Tag Helpers) — this propagates everywhere at once. Worth using a stronger model (Opus) for this specific step since it's the highest-judgment, highest-leverage hour of the work.
3. Sweep individual pages for layout/copy fixes that don't fit the new system — mechanical application, fine for the default model.
4. Verify with one long-running `dotnet watch` session, checking multiple pages per pass rather than restarting per change.

## A gotcha worth knowing if you add new date-based queries
Hit and fixed a real bug while building the dashboard: comparing a `DateOnly.ToDateTime()`-derived value against a `timestamptz` column (e.g. `Membership.CreatedAt`) throws a Postgres `DateTimeKind` error — Npgsql requires `Kind=Utc` for `timestamp with time zone` columns, but `DateOnly.ToDateTime()` produces `Kind=Unspecified`. Fix: wrap with `DateTime.SpecifyKind(..., DateTimeKind.Utc)`. Only affects `DateTime`-typed timestamptz columns (`CreatedAt`, `SubmittedAt`, `Timestamp`, etc.) — comparisons against `DateOnly`-typed columns like `Booking.Date` are unaffected.

## Remaining backend work (not scheduled)
Real online payment gateway integration (the only piece of Phase 10 still missing). Per-listing "timings" edit (the 4 daily slots are still global/hardcoded, not per-listing — §37 nominally grants this but it's out of scope so far), Head of Sports system-wide Facilities/Listings management, Staff attendance tracking, and a revenue trend chart (currently just a single-month total, no historical view) not built.
