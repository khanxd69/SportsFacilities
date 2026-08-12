# Progress Log — Resume-Here Doc

Last updated: 2026-08-13 (post "complete all phases" push). Read this first in any new session before touching code.

## What this is
Sports Facilities Management & Booking Platform. Full spec in `Dev-Docs/` (56-section markdown, PlantUML diagrams, architecture-checkpoint.md with the 16-phase plan). Stack: ASP.NET Core MVC (.NET 10) + Bootstrap 5 (npm/Sass/esbuild pipeline) + PostgreSQL (native install, EF Core). Project lives at `src/SportsFacilities.Web`.

## Status: functionally complete for all 16 phases (payment gateway/email deliberately simulated), ~15-20% visually designed
Every phase in the original plan now has a real, live-verified implementation, **except** two pieces the user explicitly asked to fake rather than build for real this round (see "Deliberately simulated" below). Visual design is still stock Bootstrap — the user wants a full redesign done separately, not folded into this push. All work below was **verified live in-browser**, not just code-reviewed — see "Verification pass" for the full sweep, including exercising every new write path (not just viewing existing data).

## Deliberately simulated, not real (explicit user decision, not a gap)
- **Online payment gateway** (Phases 10/15): fully functional Pending → Completed/Failed state machine with real `Payment` rows — but the "gateway" is `Services/PaymentGatewayService.cs`, a same-process simulator, not a real provider. Every method is commented `// SIMULATED GATEWAY` with a `v2/MVP TODO` marking exactly what a real integration (e.g. Stripe) would replace. User's words: "make it functional without api approval for now... when we make mvp we put api connection over there."
- **Real email delivery** (Phase 15): stays console-mock (`MockEmailSender`, dev-mode passwords shown on-screen). User wants this deferred to a future "2.0" pass, done after the whole system is otherwise complete.
- **Visual/design pass**: explicitly deferred to a separate future session — "we will revamp and redesign completely in next window."

## What's built
- **Auth**: real cookie auth, hashed passwords, student/outsider signup with system-generated credentials (mock email — logged to console), customer + admin login, forced password-change flow for new admin accounts (`AccountController.ChangePassword`), `CustomerOnly`/`AdminOnly`/`HeadOfSportsOnly`/`ChiefOnly`/`StaffOnly` authorization policies.
- **Design system**: Tag Helpers in `TagHelpers/` (`sf-button`, `sf-card`, `sf-input`, `sf-select`, `sf-modal`, `sf-status-badge`) + layout partials in `Views/Shared/` (`_Navbar`, `_Footer`, `_CustomerSidebar`, `_AdminSidebar`, `_CustomerLayout`, `_AdminLayout`). **These ~10 files are the highest-leverage redesign target** — every page consumes them.
- **Landing page, Facilities discovery, Booking** (date/slot/capacity/price, 24h cancellation, Golf excluded per spec). Time slots are now **per-listing and Chief-editable** (`ListingTimeSlot` entity, `ChiefController.AddTimeSlot`/`ToggleTimeSlot`) instead of one global fixed 4-slot schedule — slots are soft-toggled (`IsActive`), never deleted, same as every other status-driven entity in this codebase. `Constants/BookingSlots.Daily` now only serves as the seed default and a defensive fallback.
- **Membership** (plan discovery, real file upload for documents, eligibility rules). Approval → payment → activation is now a real 3-step flow (see Payments below), not immediate activation.
- **Family Membership** (add/view, Bachelor/Master only) — gated on `Membership.Status == Active`, which now correctly means "approved *and* paid," not just "approved."
- **Payments (real, both methods)**: `Payment` entity now gets a row for *every* booking/membership, not just Staff cash ones.
  - Cash: unchanged — Staff/Chief records it directly, `Status = Completed` immediately.
  - Online (self-service): `Services/PaymentGatewayService.cs` (SIMULATED GATEWAY, see above) creates a `Pending` payment; the customer completes or cancels it at `/Payments/Pay/{id}` (`PaymentsController`). Completing a booking payment doesn't change the booking (already Confirmed/slot-reserved at creation, same as a Cash booking); completing a membership payment is what actually flips `Membership.Status` from `Pending` to `Active` and stamps `StartDate`/`ExpiryDate`. Cancelling marks the payment `Failed` and leaves the booking/membership as-is — the customer can retry via `RetryBookingPayment`/`RetryMembershipPayment`, which starts a fresh `Pending` payment. Full state machine (`Pending → Completed`, `Pending → Failed → Pending → Completed`) verified live.
- **Admin hierarchy (real, not simulated), full chain**:
  - Head of Sports creates Chief accounts (`HeadOfSportsController`) — temp credentials + forced password change. All **3 facilities now have a Chief** (Gymnasium: Bilal Ahmed, Squash & Outdoor Sports: Hina Rana, Golf: Usman Tariq — the last one closes a real gap, see "Fixed this session" below).
  - Chief reviews membership applications end-to-end (`ChiefController`) — verify documents → Approve (creates the Membership as `Pending` + starts an Online payment) or Reject with a reason.
  - Chief creates Staff accounts and assigns them specific listings (`ChiefController.CreateStaff`/`AssignListings`, `StaffListingPermission`).
  - Chief manages listing capacity/status/pricing **and now time slots** (`ChiefController.EditListing` + `AddTimeSlot`/`ToggleTimeSlot`), scoped to their own facility.
  - Staff dashboard shows only assigned listings + today's bookings on them; Staff can search members and create an offline booking with a real Cash payment record; Staff can also **self check-in/check-out** (`StaffController.CheckIn`/`CheckOut`, new `Attendance` entity, one row per staff per day).
  - Head of Sports has a **system-wide Facilities/Listings oversight page** (`/HeadOfSports/Facilities`, read-only — editing stays Chief-scoped, this is visibility only), a **real Attendance viewer** (`/HeadOfSports/Attendance`), and a **Reports page** (`/HeadOfSports/Reports`) with a 6-month Cash/Online revenue trend table (no chart library — table only, since visual work is deferred).
- **Audit Trail** (`AuditLog` entity, `AuditService.LogAsync`): logs Chief/Staff creation, listing assignment, document verification, application approve/reject, offline cash bookings, customer booking cancellations, listing time-slot add/toggle, and booking/membership payment completion. Head of Sports has a real, filterable viewer (`/HeadOfSports/AuditLogs`). Staff check-in/out is deliberately **not** audit-logged — it's a routine personal action, not the kind of sensitive action this trail covers. Only covers actions performed *after* it was added — nothing retroactive.
- **Head of Sports dashboard** (`/HeadOfSports`): real stats including **"Staff Present Today"** (was a literal "not yet available" placeholder, now a real count from `Attendance`) and **Revenue This Month**, which now sums `Payment.Amount where Status == Completed` (Cash + Online) instead of summing `Booking.Price`/`MembershipPlan.BasePrice` directly — a real accuracy fix, since Payment rows exist for every path now. Verified the new number by hand against known test payments after every write action.

## Fixed this session: Golf Membership applications had no reviewer
Found during the prior session's live verification: a Golf Membership application appeared in the Head of Sports' system-wide view but never in any Chief's approval queue, because `Facility.ChiefAccountId` (nullable by design) was null for the Golf facility — no Chief had ever been created for it. `ChiefController`'s queue-scoping logic itself was correct; this was purely a missing-data gap, not a code bug (`Facility.ChiefAccountId` being nullable is intentional — see the model's own comment — so a facility can legitimately sit Chief-less for a while). Fixed by creating a Golf Chief (`usman.tariq@example.com`) through the existing, already-working Create Chief flow — zero code change needed. Verified end-to-end: the previously-stuck application (Fatima Sheikh, Golf Membership) now appears in the new Chief's queue, was approved, and the resulting membership was paid and activated.

## Known placeholders (flagged intentionally, not bugs)
- Booking/membership pricing are fabricated round numbers (PKR 500 / 5000 / 8000) — no real prices exist anywhere in the source docs.
- Online payment gateway and real email are simulated, not real — see "Deliberately simulated" above, this is an explicit user decision for this round, not a gap.
- Golf Membership restricted to Master Student; Golf has no booking at all — both per spec.
- `/StyleGuide` route is a dev component reference page, not a real feature.
- Chief-facility-to-membership-type mapping is a [REC] interpretation (see `ChiefController` comments) — Gymnasium Membership spans 2 facilities, spec doesn't name a single reviewing Chief if they have different people assigned.
- Records created before the Online-payment path existed (or before `Payment` existed at all) have no Payment row and were never backfilled.

## Test accounts (local dev DB)
All passwords below are **`Test1234!`**.
- Head of Sports: `head@example.com`
- Chief (Gymnasium facility): `bilal.ahmed@example.com`
- Chief (Squash & Outdoor Sports facility): `hina.rana@example.com`
- Chief (Golf facility): `usman.tariq@example.com` — created this session to close the Golf-reviewer gap above.
- Staff (assigned to Badminton + Gym only): `sara.malik@example.com`
- Bachelor Student: `ayesha.khan@example.com` — Active Gymnasium membership (`MEM-000001`) with one family member; multiple bookings across Confirmed/Cancelled, one with a Failed→retried→Completed Online payment (Gym, exercises the full payment state machine).
- Outsider: `test.outsider@example.com` — Active Gymnasium membership (`MEM-000002`).
- Master Student: `fatima.sheikh@example.com` — Active Golf Membership (`MEM-000003`), approved and paid this session; also has a Basketball booking paid Online.

If passwords are lost again: generate a `Microsoft.AspNetCore.Identity.PasswordHasher<T>` hash for a known password (throwaway console app referencing `Microsoft.AspNetCore.App`, no NuGet package needed — the hash format doesn't depend on `T`), then `UPDATE "AdminAccounts"/"Users" SET "PasswordHash" = ...` via psql. Non-destructive, far cheaper than resetting the DB. Local Postgres connection string lives in `dotnet user-secrets` (`ConnectionStrings:DefaultConnection`); `psql.exe` is at `C:\Program Files\PostgreSQL\18\bin\psql.exe` (not on PATH).

## To run locally
```
cd src/SportsFacilities.Web
npm run build          # compiles Bootstrap/Sass/JS to wwwroot/dist
dotnet watch run        # hot-reloads Razor/CSS — use this over `dotnet run` for a design pass
```
PostgreSQL must be running locally; connection string lives in `dotnet user-secrets`, not in any tracked file. EF Core migrations are **not** auto-applied on startup — after pulling schema changes, run `dotnet ef database update` (if `dotnet ef` isn't on PATH, it's installed at `%USERPROFILE%\.dotnet\tools\dotnet-ef.exe`).

## Git state
Three commits on `master` as of the last commit: `1ae3fa5` (Phase 1 scaffold), `1a15b41` (Phases 2-8), `eba0133` (Phase 9 + full admin hierarchy + audit trail). Everything in this update (payments, per-listing timings, attendance, HoS Facilities/Reports/Attendance pages, the Golf Chief fix) is **uncommitted** as of this note — check `git status` before assuming otherwise.

## Recommended plan for the redesign day (not started yet)
1. Load a design-taste skill (`hallmark`, `design-taste-frontend`, or `high-end-visual-design`) before starting.
2. Redesign the ~10 shared component/layout files first (design tokens in `site.scss`, then the Tag Helpers) — this propagates everywhere at once. Worth using a stronger model (Opus) for this specific step since it's the highest-judgment, highest-leverage hour of the work.
3. Sweep individual pages for layout/copy fixes that don't fit the new system — mechanical application, fine for the default model.
4. Verify with one long-running `dotnet watch` session, checking multiple pages per pass rather than restarting per change.

## A gotcha worth knowing if you add new date-based queries
Comparing a `DateOnly.ToDateTime()`-derived value against a `timestamptz` column (e.g. `Membership.CreatedAt`) throws a Postgres `DateTimeKind` error — Npgsql requires `Kind=Utc` for `timestamp with time zone` columns, but `DateOnly.ToDateTime()` produces `Kind=Unspecified`. Fix: wrap with `DateTime.SpecifyKind(..., DateTimeKind.Utc)`. Only affects `DateTime`-typed timestamptz columns (`CreatedAt`, `SubmittedAt`, `Timestamp`, etc.) — comparisons against `DateOnly`-typed columns like `Booking.Date` are unaffected. Used again this session in `HeadOfSportsController.Reports()`'s month-grouping query.

## Remaining work (not scheduled)
- Real payment gateway API integration and real email delivery — both intentionally deferred per the user's explicit decision this session (see "Deliberately simulated").
- The full visual/design redesign pass — also explicitly deferred to a separate session.
- Nothing else from the original 16-phase plan is outstanding.
