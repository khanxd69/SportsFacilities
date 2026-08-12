# Bahria Town Sports Facilities MVP — Architecture Checkpoint

Synthesized from: `system-understanding` (Pasted markdown, 56 sections), `PlantUML diagram set`, `AI Development Instructions`, `AGENTS.md`, and the module-architecture diagram image. This is a planning document only — no implementation code is included.

Legend used throughout: **[SPEC]** = explicitly stated in the source documents. **[REC]** = my recommendation, not specified, needs your confirmation.

---

## 0. What I understood — quick recap

- **5 core concepts [SPEC]:** Facility → Listing → Membership → Booking → Role.
- **3 facilities [SPEC]:** Gymnasium (6 listings), Squash & Outdoor Sports (9 listings), Golf (2 listings, intentionally simplified/info-only in the prototype).
- **2 memberships [SPEC]:** Gymnasium Membership (covers Gymnasium + Squash/Outdoor facilities), Golf Membership (covers Golf, Master-student-eligible — see open question §10.1).
- **3 customer categories [SPEC], fixed for life of account:** Bachelor Student, Master Student (both require P Number, both support family membership), Outsider (no P Number, no family membership, can book with or without membership).
- **3 admin roles [SPEC], internally provisioned only:** Head of Sports (system scope), Chief (facility scope, one per facility), Staff (assigned-listing scope).
- **Family membership [SPEC]:** Son/Daughter/Wife/Parent, each gets own member/card ID, all linked to primary student's P Number and membership — never independent primary owners.
- **Booking [SPEC]:** hourly slots; capacity-based for gym-style listings (no individual court modeling in prototype, but data model must not block adding it later); member-access hours are protected and cannot be double-sold as paid slots; 24h cancellation cutoff; 5-second concurrent-booking resolution window; staff can create today/future bookings only, never modify past ones.
- **Membership lifecycle [SPEC]:** Application → digital docs → Chief review → physical doc verification (Chief only) → approval → payment → Active. Renewal has a 3-day grace period with retained access; no resubmission of original docs required; nothing is ever hard-deleted (status transitions only); historical transaction prices are immutable even if pricing changes later.
- **Payments [SPEC]:** Online (bank/gateway API) and Cash (recorded by Staff/Chief only), both logged with method/status/recorded_by.
- **Zero-trust/immutability [SPEC]:** No hard deletes anywhere operational — bookings, payments, memberships, applications, documents, attendance, audit records, staff actions all use status transitions.
- **RBAC [SPEC]:** Login tabs are routing only, not permission grants — backend must independently verify stored role for every request. Public signup can never create Staff/Chief/Head accounts.
- **Explicitly deferred out of MVP [SPEC]:** individual court/resource allocation, real Golf booking engine, bucket inventory, automated biometric integration, advanced refunds/reconciliation, advanced cancellation policy, advanced notifications, detailed accounting/analytics, automated physical-document verification. These need **architectural placeholders**, not implementations.

---

## 1. Implementation Plan

### Phase-by-phase (matches the source documents' recommended order almost exactly — I did not reorder it) [SPEC ordering, REC detail within each phase]

| Phase | Scope | Key deliverables |
|---|---|---|
| 0 | Repo audit (mandatory before any code) | Inventory of existing stack/routes/components, gaps, conflicts — reported before touching code |
| 1 | Foundation | Framework scaffold, design tokens, routing skeleton, env/config conventions, mock-data layer isolated from real services |
| 2 | Design system | Button, Input, Select, Card, Badge/Status, Modal, Table, Navbar, Footer, CustomerSidebar, AdminSidebar |
| 3 | Landing page | Header, hero, category chips, featured facilities, "how it works", membership teaser, footer |
| 4 | Authentication | Login-type selector (Bachelor/Master/Outsider/Administration), student signup, outsider signup, admin login (role sub-selector is UI-only), verification/pending state, credential-email state, forgot-password UI, error states |
| 5 | Customer dashboard shell | Nav, empty states, profile |
| 6 | Facilities & listings (discovery) | Facility list/detail, listing list/detail, availability display, membership-access info surfaced per listing |
| 7 | Booking | Date/slot selection, availability check, price resolution (category × membership × booking-type), payment handoff, booking summary, cancellation (>24h only), booking status states |
| 8 | Membership | Plan discovery, application form, document upload (digital), status tracking (Pending/Active/Expired/Rejected/Grace/Cancelled — cancelled only pre-activation per rule "cannot be cancelled after subscription") |
| 9 | Family membership | Add/view family members (Bachelor/Master only), per-member card/status, relationship constrained to Son/Daughter/Wife/Parent |
| 10 | Payments & history | Online payment state machine (pending/success/failure), cash-payment record view, booking/payment history |
| 11 | Staff module | Assigned listings, today's/future bookings, offline/cash booking, active-member search & verification (view-only, no approve/verify-document powers), own attendance view |
| 12 | Chief module | Facility dashboard, listing/pricing/timing edit (own facility only), application review + physical-document verification, staff create/assign/permission-edit, bookings, facility-scoped reports |
| 13 | Head of Sports module | System-wide facilities/listings, members/memberships, Chief creation, staff oversight, all bookings, revenue + reports, audit log viewer |
| 14 | Authorization/backend integration | Wire real role checks server-side; frontend hiding is UX only, never the security boundary |
| 15 | Email/payment integrations | Real credential-email provider, real/sandboxed payment gateway |
| 16 | Final testing & polish | Full regression against source docs, responsive pass, role-permission matrix pass |

### Cross-cutting rules that apply to every phase [SPEC]
- One module at a time; inspect before modifying; never touch unrelated modules.
- Every screen implements idle/loading/success/empty/validation-error/server-error/permission-denied/session-expired states.
- Mock data lives in an isolated, clearly labeled layer — never mixed into "real" service code.
- `docs/development-plan.md` gets updated after every module (source documents already give you the checklist template — reuse it verbatim in the repo).
- Agent reports after every task: implemented / files changed / behavior / role impact / tests performed / limitations / next step. This is already encoded in your `AGENTS.md` — I'd keep it as-is.

---

## 2. Recommended Project Folder Structure [REC — depends on stack, see §10.2]

Assuming a React/TypeScript SPA-style frontend with a separate API backend (rationale in §10.2):

```
/docs
  system-understanding.md
  uml-architecture.md
  ui-ux-design.md
  development-plan.md

/apps
  /web                          # customer + admin frontend (or split if you prefer two apps)
    /src
      /app                      # routing/entry
      /components
        /ui                     # Button, Input, Select, Card, Modal, Badge, Table
        /layout                 # Navbar, Footer, CustomerSidebar, AdminSidebar
        /facilities              # FacilityCard, FacilityFilters, FacilityGallery, Availability
        /booking                 # DateSelector, SlotSelector, BookingSummary, BookingCard
        /membership               # MembershipCard, MembershipStatus, DigitalMemberCard
        /family                   # FamilyMemberCard, AddFamilyMemberForm
        /staff /chief /head        # role-specific composed views only (not duplicated primitives)
      /features                  # one folder per business module: auth, booking, membership, family, payments, staff, chief, head, reports, audit
      /services                  # API client abstraction — UI never talks to fetch/axios directly
      /mocks                     # isolated, labeled mock data + mock service implementations
      /types                     # User, Facility, Listing, Membership, FamilyMember, Booking, Payment, Staff/Admin entities
      /constants                 # centralized role/category/status enums — never scattered string literals
      /styles                    # design tokens (white/navy)

  /api                           # backend service
    /src
      /modules
        auth/
        facilities/
        listings/
        membership/
        family/
        booking/
        payments/
        staff/
        chief/
        head/
        reports/
        audit/
      /middleware                # authentication, RBAC/authorization, validation
      /db                        # models/schema, migrations
      /services                  # payment-gateway adapter, email adapter (both swappable/mockable)

/packages (optional, REC)
  /shared-types                  # if types are shared between web and api in a monorepo
```

Key structural principles taken directly from your instructions: components grouped by responsibility, no role-specific duplicate primitives, API access behind a service abstraction, role/category values centralized, mock data isolated and labeled.

---

## 3. Module Dependency Order

This is the *build* order (what must exist before the next thing can be built), which is slightly more granular than the phase table above:

1. **Design tokens + primitives** (Button/Input/Select/Card/Badge/Modal/Table) — everything else depends on these.
2. **Constants/enums** (roles, categories, statuses) — auth, booking, membership all reference these.
3. **Auth module** (login/signup UI + mock auth state) — dashboards can't route without it.
4. **Layout shells** (CustomerLayout, AdminLayout with role-aware nav) — depends on auth.
5. **Facility & Listing discovery** — depends on layout; no dependency on booking yet.
6. **Booking module** — depends on facility/listing discovery (needs a listing to book) and constants (category/status).
7. **Membership module** — depends on auth (user identity) and constants; independent of booking, but booking's price-resolution step depends on membership status, so **membership status must exist (even mocked) before booking pricing logic is finalized.**
8. **Family membership** — depends on membership module (a family member hangs off an active/pending primary membership) and only renders for Bachelor/Master.
9. **Payments** — depends on booking (booking payment) and membership (membership payment); build as one shared payment-state module consumed by both, not two separate payment flows.
10. **Staff module** — depends on booking (offline booking), payments (cash recording), membership (verification, read-only).
11. **Chief module** — depends on membership (approval/doc verification), staff (create/assign), listing (pricing/timing edit), booking (facility-scoped management).
12. **Head of Sports module** — depends on everything above; it's the system-wide read/manage surface plus Chief creation, reports, and audit.
13. **Reporting & Audit** — depends on booking, payments, membership, attendance all emitting the events/records reports read from. Audit logging itself should be wired in as each write-action module is built (not bolted on at the end), even though the *audit viewer UI* is last.
14. **Real backend/authorization** — replaces mocked role checks across every module above; must not require UI rewrites if the service-abstraction layer was respected.

---

## 4. Database / Data Models Required for the MVP

Base entity set is **[SPEC]** (§48 of the source doc, matches the diagram's DB tier exactly: Users, Facilities, Listings, Schedules, Access Rules, Chiefs, Staff, Staff Listing Permissions, Memberships, Membership Applications, Documents, Bookings, Payments, Attendance, Audit Logs). Field-level detail below expands the spec's core-fields into a workable schema; expansions are marked **[REC]**.

**Users**
`user_id, member_id (nullable until membership), name, category (bachelor/master/outsider), p_number (nullable for outsider), email, phone, designation (nullable for outsider), status, created_at` — *[SPEC fields + REC status/created_at]*

**FamilyMembers** *[REC — implied by §6A but not in the §48 table, needs its own entity]*
`family_member_id, primary_user_id (FK Users), name, relationship (son/daughter/wife/parent), member_card_id, status, created_at`

**AdminAccounts** *[REC — separates internal roles from the customer Users table since public signup must never reach these]*
`admin_id, name, email, role (head/chief/staff), status, must_change_password`

**Facilities**
`facility_id, name, description, chief_id (FK), status` — *[SPEC]*

**Listings**
`listing_id, facility_id (FK), name, description, photos[], capacity (nullable — used for gym-style capacity listings), status` — *[SPEC]*

**Pricing** *[REC — the spec calls for pricing "configurable by facility, listing, user category, membership status, and booking type" (§12) but doesn't give a table shape]*
`pricing_id, listing_id (FK), user_category, membership_status (member/non-member), booking_type, price, effective_from`
> Historical bookings store their own `price` snapshot (§46/§54.28) — Pricing table drives *new* bookings only, never retroactively changes past ones.

**Schedule / TimeSlots** *[REC — expands "Schedule Architecture" §13]*
`schedule_id, listing_id (FK), day_of_week or date, start_time, end_time, slot_type (member-access / paid-bookable), status`

**AccessRules** *[REC — expands §9's "Membership Access Model" chain: User → Membership → Facility → Listing → Day → Time → Eligibility]*
`access_rule_id, membership_type (gymnasium/golf), listing_id (FK), day_of_week, start_time, end_time`

**Chiefs**
`chief_id, admin_id (FK AdminAccounts), facility_id (FK), status` — *[SPEC]*

**Staff**
`staff_id, admin_id (FK AdminAccounts), chief_id (FK), facility_id (FK, denormalized for query convenience — REC), status` — *[SPEC]*

**StaffListingPermissions**
`staff_id (FK), listing_id (FK), permission_status` — *[SPEC]*

**MembershipPlans** *[REC — the spec describes two membership *types* conceptually but doesn't define a plans table; needed to hold plan-level config like price/duration/eligible-category separately from a specific user's membership instance]*
`plan_id, type (gymnasium/golf), eligible_categories[], duration_months, base_price`

**Memberships**
`membership_id, user_id (FK) OR family_member_id (FK), plan_id (FK), member_id_code (permanent, e.g. MEM-000102), start_date, expiry_date, status (pending/active/expired/grace/rejected — never "cancelled" post-activation per §54.16), created_at` — *[SPEC + REC member_id_code/created_at]*

**MembershipApplications**
`application_id, user_id (FK), plan_id (FK), status (submitted/under-review/approved/rejected/requires-correction), reviewed_by (FK Chiefs, nullable), reviewed_at` — *[SPEC]*

**Documents**
`document_id, application_id (FK), type (cnic/medical/form/other), submission_status, verification_status (submitted/verified/rejected/requires-correction), verified_by (FK Chiefs), verified_at` — *[SPEC]*

**Bookings**
`booking_id, user_id (FK), family_member_id (FK, nullable), listing_id (FK), date, start_time, end_time, user_category, booking_type (member-access/paid), price, status (available→confirmed→checked-in/completed, or cancelled/no-show), created_by (self/staff_id), created_at` — *[SPEC]*

**Payments**
`payment_id, user_id (FK), reference_type (booking/membership), reference_id, amount, method (online/cash), status, gateway_reference (nullable), recorded_by (FK, nullable for online), created_at` — *[SPEC]*

**Attendance**
`attendance_id, staff_id (FK), date, check_in, check_out, source (manual-prototype/biometric-future)` — *[SPEC — source field explicitly anticipates the future biometric integration per §39/§54.30]*

**AuditLogs**
`audit_id, actor_id, actor_role, action, entity_type, entity_id, timestamp, previous_state, new_state` — *[SPEC]*

### Relationship notes [SPEC, from §5 and §47]
- Gymnasium Membership → many-to-many reach across Gymnasium **and** Squash/Outdoor facilities (not just one facility) — model AccessRules per listing, not per facility, so this "one membership, two facilities" relationship falls out naturally rather than needing a special case.
- Golf Membership → Golf facility only.
- A Booking belongs to a `user_id` **or** a `family_member_id`, never both, and never to "the family" as a group (§6B.2 explicitly warns against treating the family as one person).

---

## 5. API / Service Structure [REC — no API contract is specified in the source docs, this follows their module boundaries]

Group endpoints by the same modules used in the folder structure, each independently protected by role/scope:

```
/auth
  POST /auth/register/student
  POST /auth/register/outsider
  POST /auth/login/customer
  POST /auth/login/admin
  POST /auth/verify-email
  POST /auth/forgot-password

/facilities            GET (public discovery)
/listings               GET (public discovery), GET /:id/availability
/bookings
  POST   /bookings                (customer/staff create — staff sets booking_type=offline, method=cash)
  DELETE /bookings/:id            (cancel — enforces 24h cutoff server-side)
  GET    /bookings/mine
  GET    /bookings                (staff: assigned listings only; chief: facility only; head: all)

/memberships
  GET  /memberships/plans
  POST /membership-applications
  POST /membership-applications/:id/documents
  POST /membership-applications/:id/review       (chief only — approve/reject/request-correction)
  POST /membership-applications/:id/verify-document  (chief only)
  GET  /memberships/mine
  POST /memberships/:id/renew

/family-members
  POST /family-members            (bachelor/master only — server rejects for outsider role regardless of frontend)
  GET  /family-members/mine

/payments
  POST /payments/online/initiate
  POST /payments/online/webhook   (or simulated confirm endpoint for prototype)
  POST /payments/cash             (staff/chief only)

/staff       (scoped: own chief's assigned listings)
/chief       (scoped: own facility)
/head        (scoped: system-wide)
  .../reports/*
  .../audit-logs

/attendance
```

### Service-layer principle [SPEC, restated from your instructions]
Every one of these should sit behind the frontend's `/services` abstraction so the UI never encodes network/provider details, and the backend must independently re-derive the caller's role/scope from the authenticated session on every request — the URL path or a request body field claiming "I am Chief" is never trusted.

---

## 6. Authentication / Authorization Strategy

**Explicitly specified [SPEC]:**
- Public entry has 4 *tabs*: Bachelor Student, Master Student, Outsider, Administration Login. Administration login further exposes Head/Chief/Staff — but selecting a tab is navigation only.
- Public signup: Bachelor/Master/Outsider only, ever. No UI path to create Staff/Chief/Head.
- Student signup collects Full Name, P Number, Email, Designation, Phone. Outsider signup collects Full Name, Email, Phone (no P Number).
- Flow: signup → verification → account creation → generated credentials → emailed → login.
- Admin accounts are internally provisioned; Chief accounts specifically are created by Head of Sports with system-generated temp credentials and forced password change on first login (§36).
- Backend must independently verify the authenticated account's **stored** role on every protected request; a role mismatch is rejected regardless of which tab/login form was used.
- RBAC scope model: Head = SYSTEM, Chief = FACILITY (own facility only, cannot touch another Chief's), Staff = ASSIGNED LISTINGS only.

**Recommended mechanics [REC — not specified]:**
- Token-based session (JWT or equivalent) carrying `user_id`/`admin_id` + role, but treat the token's role claim as a *hint* only — re-fetch/re-verify the authoritative role from the DB on sensitive operations (or at minimum on every write), since the spec's "never trust a role from the browser" is explicit and strong.
- Middleware layer per API module enforcing scope (e.g., a Chief-scoped middleware that also checks `facility_id` ownership, a Staff-scoped middleware that checks `StaffListingPermissions`).
- Separate password-reset flow for customer vs admin accounts, since admin accounts don't go through the public signup/verification pipeline.
- Rate limiting / lockout on login — not mentioned in your docs at all; flagging as a gap worth deciding on (§10.4).

---

## 7. Reusable Component Structure

Directly from the AI Development Instructions, which I did not change — they're explicit and reasonable [SPEC]:

```
ui/       Button, Input, Select, Card, Modal, Badge, Table
layout/   Navbar, Footer, CustomerSidebar, AdminSidebar
facilities/  FacilityCard, FacilityFilters, FacilityGallery, Availability
booking/     DateSelector, SlotSelector, BookingSummary, BookingCard
membership/  MembershipCard, MembershipStatus, DigitalMemberCard
family/      FamilyMemberCard, AddFamilyMemberForm
```

Rules that matter most because they prevent the most common AI-agent failure mode (duplicating near-identical components per dashboard) [SPEC]:
- One `FacilityCard`/`BookingCard`/status-badge set used everywhere, styled via props/variants — not re-implemented per role dashboard.
- Shared status component covering Active/Pending/Expired/Confirmed/Cancelled/Rejected/Grace — since this exact status vocabulary recurs across Membership, Booking, and Application entities.
- Presentational components stay free of business logic; workflows live in `/features` or a hooks/service layer.

---

## 8. Development Phases

Already detailed as a table in §1. Restating the top-level milestones only, since your own AGENTS.md already encodes this order and I'd keep it unchanged:

Foundation → Design system → Landing → Auth → Customer dashboard → Facilities → Booking → Membership → Family → Payments/history → Staff → Chief → Head → Authorization/backend integration → Email/payment integrations → Final testing.

Each phase gate should require, before moving on: build passes, manual test of the affected flow, responsive check, role-permission check where relevant — this is your own testing rule, reused as the phase-exit criteria.

---

## 9. Testing Strategy

**Per-module minimum [SPEC, from AGENTS.md/instructions doc]:**
1. Build/type check
2. Lint if configured
3. Relevant automated tests if configured
4. Run the application
5. Manual test of the affected flow
6. Responsive check
7. Role/permission check where relevant

**What I'd add on top, since none of the docs specify an automated-testing framework or coverage target [REC]:**
- Unit tests for pure business-rule functions specifically — price resolution (category × membership × booking-type), member-access-hour protection (rejecting a paid booking against a protected slot), 24h cancellation cutoff, 3-day grace-period calculation, concurrent-booking 5-second-window resolution. These are the rules most likely to have off-by-one or timezone bugs, and they're independent of UI framework choice.
- A role-permission matrix test suite — one automated pass that, for each of the 6 roles/categories, asserts protected endpoints return 403 rather than relying only on manual spot-checks per module.
- Since operational records are never deleted, add a regression check that update/status-change endpoints never expose a hard-delete path.

---

## 10. Conflicts, Missing Requirements, and Ambiguities

These are things I would **not** resolve on my own — flagging per your own "report, don't silently resolve" rule.

### 10.1 Golf Membership eligibility is ambiguous
§8 says Golf Membership "is restricted according to the defined eligibility rules, with Master students being the current intended eligible category," but no section actually defines those eligibility rules, and nothing says whether Bachelor Students or Outsiders are excluded outright or just deprioritized. Golf booking itself is out of scope for the prototype, so this may not block early phases, but the **Membership Plans / eligible_categories field** in the data model needs a real answer before the Membership module ships.

### 10.2 No technology stack is specified anywhere
None of the four documents name a frontend framework, backend language, or database engine. The diagram says "Relational Database" generically. My folder structure and API examples above assume a React/TypeScript frontend + a Node-style API + a relational DB, purely because that's a common, beginner-readable pairing consistent with "keep code beginner-readable" and "reuse Button/Input/Select/..." component language — **this is my assumption, not a requirement.** Please confirm the intended stack (or tell me if it should be decided at Phase 0 during the repo audit, e.g. if you're starting from an existing scaffold).

### 10.3 Pricing table shape is unspecified
§12 lists the six pricing dimensions conceptually (Bachelor/Master/Outsider × Member/Non-member) but gives no schema. I proposed a `Pricing` entity in §4 as a recommendation — worth confirming before the Booking phase, since booking's price-resolution logic depends on it.

### 10.4 No rate limiting / brute-force / session-timeout policy specified
Given the "zero-trust" language elsewhere in the docs, this feels like an intentional gap rather than an oversight, but it's not addressed anywhere. Worth a decision before Phase 4 (Auth) if you want it baked in early rather than retrofitted.

### 10.5 Refund handling on cancellation is left open
§18 defines the 24h cancellation cutoff, but §52 explicitly defers "complex refunds" out of the prototype. That leaves an implicit question: does a cancelled *paid* booking prototype-simply mark status=Cancelled with no refund action at all, or is there a minimal manual/cash-refund note field? Recommend treating this as "architectural placeholder only" per §52's own instruction, but flagging it so the UI doesn't silently promise a refund it can't fulfill.

### 10.6 Concurrent-booking 5-second window needs an implementation decision, not just a business rule
§17 states the *rule* (first completed transaction wins, loser gets slot-unavailable + void/refund) but not the *mechanism*. This is a data-integrity question (optimistic locking on the slot row vs. a distributed lock vs. DB unique-constraint-on-slot+time) that depends on the stack decision in §10.2, so it can't really be finalized until that's answered.

### 10.7 Minor terminology inconsistency, not a real conflict
AGENTS.md lists the family relationship as "Parent" (singular); the system-understanding document uses "Parents" (plural) in a couple of spots. Reads as the same concept (a parent can be added as a family member, presumably allowing more than one record if both parents are added) — flagging only so the enum value is picked once and used consistently, not because the documents actually disagree on the rule.

### 10.8 "Digital Member Card" is named but not specified
The PlantUML diagram set and the component list both name a `DigitalMemberCard` / "Member Card Generation" concept, but no document describes what it displays, whether it's QR-based, or how Staff scan/verify it versus doing a manual name+ID lookup. Given §23 explicitly limits Staff to "search active members / verify member identity / check membership validity" without mentioning a scanning mechanism, I'd treat the prototype version as a simple lookup-and-display card (name, category, member ID, status, expiry) unless you tell me otherwise — but this is a **[REC] assumption**, not something stated.

---

## Summary — what's genuinely settled vs. what needs a decision before Phase 1

**Settled and safe to build against directly:** roles, auth flow shape, signup fields, membership/family model, booking rules (hourly, capacity-based, 24h cancellation, protected access hours), payment method split, immutability/zero-delete rule, RBAC scope levels, phase order, component list, testing checklist.

**Needs a decision before coding starts:** tech stack (§10.2) — everything else in this plan (folder structure, API shape, DB engine specifics) hangs off that answer. Golf eligibility (§10.1) and pricing schema (§10.3) can be deferred until their respective phases but should be flagged in `docs/development-plan.md` as open items now so they don't get silently guessed at later.
