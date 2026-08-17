# NRC Sports Facilities Management System — Comprehensive Technical Overview

**Last Updated:** 2026-08-13  
**Status:** Functionally Complete (16 Phases) — MVP Ready with Simulated Integrations

---

## Executive Summary

This is a **Sports Facilities Management & Booking Platform** for Bahria Town's sports complex. It manages five core concepts (Facility, Listing, Membership, Booking, Role) across three facilities (Gymnasium, Squash & Outdoor Sports, Golf) serving three customer categories (CPO/Sailor [Bachelor Student], Officer [Master Student], Civilian [Outsider]) and three admin roles (S/O Sports [Head of Sports], Chief, Staff).

**Key outcome:** All 16 phases of the development plan are implemented with live verification. Every feature is functional, including membership approval workflows, booking management, payments (simulated gateway), and admin hierarchy.

---

## 1. Technology Stack

| Layer | Technology | Version | Purpose |
|-------|-----------|---------|---------|
| **Framework** | ASP.NET Core MVC | .NET 10 | Server-side web application |
| **Language** | C# | Latest | Type-safe backend code |
| **Frontend UI** | Bootstrap | 5.x | Base UI framework |
| **CSS Preprocessor** | SASS/SCSS | Via npm | Styling with design tokens |
| **Build Tool** | esbuild | Via npm | JS/CSS bundling |
| **Template Engine** | Razor | Built-in | Server-side HTML rendering |
| **Tag Helpers** | ASP.NET Core | Built-in | Component abstraction layer |
| **ORM** | Entity Framework Core | 10.0.11 | Database abstraction |
| **Database** | PostgreSQL | 18+ | Relational data persistence |
| **Authentication** | ASP.NET Core Identity | Built-in | Cookie-based session auth |
| **Authorization** | RBAC Policies | Built-in | Role-based access control |

### Development & Deployment Tools
- **Build:** `dotnet build`, `npm run build` (CSS/JS pipeline)
- **Run:** `dotnet watch run` (hot-reload for design work) or `dotnet run`
- **CLI:** GitHub `gh` command available for PR/issue management
- **Package Management:** npm (frontend), NuGet (backend)

---

## 2. Architecture Overview

### High-Level Design Pattern: MVC + Service Layer

```
┌─────────────────────────────────────────────────────┐
│                    Client Browser                   │
└────────────────────┬────────────────────────────────┘
                     │ HTTP/Razor Views
┌─────────────────────────────────────────────────────┐
│  ASP.NET Core MVC Application Layer                 │
│  ┌────────────────────────────────────────────────┐ │
│  │ Controllers (AccountController, etc.)          │ │
│  │ ├─ Route requests to business logic            │ │
│  │ └─ Return Razor views or redirects             │ │
│  └────────────────────────────────────────────────┘ │
│  ┌────────────────────────────────────────────────┐ │
│  │ Razor Views & Tag Helpers                      │ │
│  │ ├─ Presentational layer (no business logic)   │ │
│  │ └─ Design tokens (navy/gold/Inter/Cormorant)  │ │
│  └────────────────────────────────────────────────┘ │
│  ┌────────────────────────────────────────────────┐ │
│  │ Services & Service Locator Pattern             │ │
│  │ ├─ AuthService (login/signup/password hash)   │ │
│  │ ├─ PaymentGatewayService (SIMULATED)          │ │
│  │ ├─ EmailSender (mock console output)          │ │
│  │ ├─ AuditService (log all write actions)       │ │
│  │ └─ Other domain services                      │ │
│  └────────────────────────────────────────────────┘ │
│  ┌────────────────────────────────────────────────┐ │
│  │ Entity Framework Core (DbContext)              │ │
│  │ └─ ORM + migrations + schema management       │ │
│  └────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────┘
                     │ SQL Queries
┌─────────────────────────────────────────────────────┐
│           PostgreSQL Relational Database            │
│           ├─ Users, AdminAccounts, Facilities       │
│           ├─ Listings, Bookings, Memberships        │
│           ├─ Payments, Audit Logs, Attendance       │
│           └─ Historical records (never deleted)     │
└─────────────────────────────────────────────────────┘
```

### Key Design Principles (From Spec)

1. **No Hard Deletes:** Every entity uses status transitions (Pending→Active→Expired, etc.), never hard deletion.
2. **Zero-Trust RBAC:** Backend independently verifies stored role on every request; frontend hiding is UX only.
3. **Service Abstraction:** Controllers call services, never access DbContext directly; swappable for testing.
4. **Immutable Pricing:** Historical booking prices are snapshots; schema changes don't retroactively alter past records.
5. **Audit Trail:** Every sensitive action (Chief/Staff creation, document verification, payments, cancellations) is logged with actor, timestamp, previous state, new state.

---

## 3. Project Structure

```
C:\Users\hassa\Desktop\Hassan\NRC-SPORTS-A -Version-2\
├── .git/                           # Git history & metadata
├── .claude/                        # Claude Code IDE config
├── Dev-Docs/                       # Project documentation
│   ├── architecture-checkpoint.md   # 16-phase plan, DB schema, API shape
│   ├── progress-log.md              # Session-by-session development log
│   ├── SYSTEM-OVERVIEW.md           # This file
│   └── Pasted markdown.md
├── SportsFacilities.slnx            # Visual Studio solution file
├── .gitignore                       # Version control ignore rules
└── src/
    └── SportsFacilities.Web/        # Main ASP.NET Core MVC application
        ├── Program.cs               # Startup configuration, DI container
        ├── appsettings.json         # App settings (logging, auth policies)
        ├── appsettings.Development.json
        ├── package.json             # npm dependencies (Bootstrap, SASS, esbuild)
        ├── package-lock.json
        ├── SportsFacilities.Web.csproj  # Project file (target framework, NuGet packages)
        │
        ├── Controllers/             # HTTP request handlers
        │   ├── AccountController.cs      # Signup, login, password change
        │   ├── BookingController.cs      # Booking creation, cancellation, history
        │   ├── MembershipController.cs   # Plan discovery, applications, renewal
        │   ├── FacilityController.cs     # Facility & listing discovery
        │   ├── StaffController.cs        # Staff dashboard, bookings, check-in/out
        │   ├── ChiefController.cs        # Chief dashboard, document verification, staff mgmt
        │   ├── SoSportsController.cs     # S/O Sports (Head of Sports) dashboards
        │   ├── PaymentsController.cs     # Payment initiation, webhook simulation
        │   ├── HomeController.cs         # Landing page, public routes
        │   └── StyleGuideController.cs   # Dev reference page (not a real feature)
        │
        ├── Views/                   # Razor view templates (one per action)
        │   ├── Shared/
        │   │   ├── _Layout.cshtml        # Default layout with navbar/footer
        │   │   ├── _Navbar.cshtml        # Navy/gold navigation header (ported design)
        │   │   ├── _Footer.cshtml        # Footer with crest logo
        │   │   ├── _CustomerLayout.cshtml    # Layout for customer-facing pages
        │   │   ├── _AdminLayout.cshtml      # Layout for admin pages
        │   │   ├── _CustomerSidebar.cshtml  # Customer nav sidebar
        │   │   ├── _AdminSidebar.cshtml     # Admin nav sidebar (role-aware)
        │   │   ├── _Fonts.cshtml            # Google Fonts link (Inter, Cormorant Garamond)
        │   │   └── [Other shared partials]
        │   ├── Home/
        │   │   └── Index.cshtml         # Landing page (hero, stats, registration, about)
        │   ├── Account/
        │   │   ├── Register.cshtml      # Signup type selector (4 tabs)
        │   │   ├── RegisterStudent.cshtml
        │   │   ├── RegisterCivilian.cshtml
        │   │   ├── Login.cshtml
        │   │   ├── ChangePassword.cshtml
        │   │   └── [Other auth views]
        │   ├── Booking/
        │   │   ├── Index.cshtml         # Booking list/history
        │   │   ├── Create.cshtml        # Date/slot/price selection
        │   │   └── Details.cshtml
        │   ├── Membership/
        │   │   ├── Index.cshtml         # Plan discovery
        │   │   ├── Apply.cshtml         # Application form + document upload
        │   │   ├── Status.cshtml        # Membership status & details
        │   │   └── [Other membership views]
        │   ├── Facility/
        │   │   ├── Index.cshtml         # Facility/listing discovery
        │   │   └── Details.cshtml
        │   ├── Staff/, Chief/, SoSports/   # Admin role-specific dashboards
        │   │   └── [Views for each admin section]
        │   └── Payments/
        │       └── Pay.cshtml           # Payment form (simulated gateway)
        │
        ├── Models/                  # View models + Entity models
        │   ├── Account/
        │   │   ├── RegisterViewModel.cs
        │   │   ├── RegisterStudentViewModel.cs
        │   │   ├── RegisterCivilianViewModel.cs
        │   │   ├── LoginViewModel.cs
        │   │   └── [Other auth models]
        │   ├── Admin/
        │   │   ├── SoSportsDashboardViewModel.cs  # (was HeadOfSports)
        │   │   ├── ChiefDashboardViewModel.cs
        │   │   └── [Admin view models]
        │   ├── Facility/
        │   │   ├── FacilityViewModel.cs
        │   │   └── ListingViewModel.cs
        │   ├── Booking/
        │   │   └── [Booking-related view models]
        │   ├── Membership/
        │   │   └── [Membership-related view models]
        │   ├── Database/              # EF Core entity definitions
        │   │   ├── User.cs
        │   │   ├── AdminAccount.cs
        │   │   ├── Facility.cs
        │   │   ├── Listing.cs
        │   │   ├── Booking.cs
        │   │   ├── Membership.cs
        │   │   ├── MembershipApplication.cs
        │   │   ├── Payment.cs
        │   │   ├── FamilyMember.cs
        │   │   ├── Staff.cs
        │   │   ├── ListingTimeSlot.cs
        │   │   ├── Document.cs
        │   │   ├── Attendance.cs
        │   │   ├── AuditLog.cs
        │   │   └── [Other entities]
        │   └── [Other view models]
        │
        ├── Data/                    # EF Core DbContext & database setup
        │   ├── SportsFacilitiesDbContext.cs  # DbContext definition
        │   ├── DbSeeder.cs                   # Seed default data (3 facilities, test accounts)
        │   └── [Configuration classes]
        │
        ├── Migrations/              # EF Core migration history
        │   ├── [Date]_InitialCreate.cs
        │   ├── [Date]_AddPayments.cs
        │   └── [Latest]_Up.cs
        │
        ├── Services/                # Business logic & external integrations
        │   ├── PaymentGatewayService.cs   # SIMULATED payment processor
        │   ├── AuditService.cs            # Audit logging
        │   ├── AuthService.cs             # Custom auth helpers
        │   ├── MockEmailSender.cs         # Console-output email (dev mode)
        │   └── [Other services]
        │
        ├── Constants/               # Centralized enums & constants
        │   ├── CustomerCategory.cs      # CpoSailor, Officer, Civilian (was BachelorStudent, MasterStudent, Outsider)
        │   ├── AdminRole.cs             # SoSports, Chief, Staff (was HeadOfSports, Chief, Staff)
        │   ├── BookingStatus.cs         # Available, Confirmed, Completed, Cancelled, NoShow
        │   ├── MembershipStatus.cs      # Pending, Active, Expired, Rejected, Grace, Cancelled
        │   ├── PaymentStatus.cs         # Pending, Completed, Failed
        │   ├── BookingSlots.cs          # Hourly time slots (4-slot default)
        │   ├── MembershipType.cs        # Gymnasium, Golf
        │   ├── RelationshipType.cs      # Son, Daughter, Wife, Parent
        │   ├── ApplicationStatus.cs     # Submitted, UnderReview, Approved, Rejected, RequiresCorrection
        │   ├── *Extensions.cs           # Extension methods (e.g., DisplayName())
        │   └── [Other constants]
        │
        ├── TagHelpers/              # Custom Razor tag helpers (design system components)
        │   ├── SfButtonTagHelper.cs     # <sf-button> → styled <button>
        │   ├── SfCardTagHelper.cs       # <sf-card> → card layout
        │   ├── SfInputTagHelper.cs      # <sf-input> → styled <input>
        │   ├── SfSelectTagHelper.cs     # <sf-select> → styled <select>
        │   ├── SfModalTagHelper.cs      # <sf-modal> → modal dialog
        │   ├── SfStatusBadgeTagHelper.cs   # <sf-status-badge> → status display
        │   └── [Other tag helpers]
        │
        ├── ClientApp/               # Frontend CSS/JS (npm-managed)
        │   ├── styles/
        │   │   ├── site.scss            # Design tokens (navy/gold SCSS vars, Bootstrap overrides)
        │   │   └── [Other SCSS files]
        │   ├── js/
        │   │   └── [JavaScript utilities if any]
        │   └── [Compiled to wwwroot/dist/ via esbuild]
        │
        ├── wwwroot/                 # Static assets (CSS, JS, images, compiled dist/)
        │   ├── dist/
        │   │   ├── site.css             # Compiled Bootstrap + design tokens
        │   │   └── site.js
        │   ├── images/
        │   │   ├── logo-white.png       # White crest logo
        │   │   ├── logo-navy.png        # Navy crest logo
        │   │   ├── officer-photo.jpg    # Leadership section photo
        │   │   └── [Other images]
        │   ├── lib/
        │   │   └── [Third-party JS libraries from npm]
        │   └── [Other static files]
        │
        ├── App_Data/                # File uploads directory
        │   └── uploads/
        │       ├── 1/, 2/, 3/...    # Per-user document folders
        │       └── [Uploaded membership docs]
        │
        ├── Properties/              # Project metadata
        │   └── launchSettings.json  # Profile configs (URLs, environment vars)
        │
        └── bin/, obj/, node_modules/ # Build output & dependencies (not tracked)
```

---

## 4. Core Modules & Their Responsibility

### 4.1 **Authentication & Authorization** (AccountController, AuthService)

**Responsibility:** User login, signup, session management, role-based access control.

| Feature | Scope |
|---------|-------|
| Public Signup | 3 flows: RegisterStudent (CPO/Sailor, Officer), RegisterCivilian (no P-number) |
| Password | Hashed (ASP.NET Core Identity), system-generated on signup, emailed (mocked to console) |
| Login | Role selector tab (4 tabs: customer types + admin), validates stored role server-side |
| Session | Cookie-based, encrypted by ASP.NET Core |
| Policies | `[Authorize(Policy = "CustomerOnly")]`, `ChiefOnly`, `SoSportsOnly`, `StaffOnly` |

**Key Rule:** Backend **independently** verifies the authenticated account's stored role on every request; browser role/tab selection is UI-only hint, never trusted.

---

### 4.2 **Facilities & Listings Discovery** (FacilityController)

**Responsibility:** Browse available sports facilities and their listings (non-booking, read-only).

| Entity | Schema | Notes |
|--------|--------|-------|
| **Facility** | `facility_id`, `name`, `chief_id` (nullable), `status` | 3 real facilities: Gymnasium, Squash & Outdoor, Golf |
| **Listing** | `listing_id`, `facility_id`, `name`, `capacity` (nullable, for gym-style), `status` | 17 total: Gym (6), Squash/Outdoor (9), Golf (2, info-only) |
| **ListingTimeSlot** | `slot_id`, `listing_id`, `day_of_week`, `start_time`, `end_time`, `slot_type`, `is_active` | Chief-editable per listing; never hard-deleted (soft toggle) |

**Public Display:** Lists all Active facilities/listings. Membership availability is surfaced per listing (protected hours for members, paid bookable for all).

---

### 4.3 **Booking** (BookingController)

**Responsibility:** Create/manage hourly sports facility bookings with capacity & membership-access rules.

| Core Rule | Implementation |
|-----------|-----------------|
| **Hourly slots** | Date + start/end time (4 default slots: 6am-8am, 8am-10am, etc. — Chief can add more) |
| **Capacity** | `Listing.Capacity` (gym-style, no individual court modeling in MVP) |
| **24h cancellation** | Cancellation only if `Now + 24h < BookingStartTime`; else error message |
| **Concurrent booking window** | 5-second transaction window; first completes, loser gets "slot unavailable" |
| **Member-access protection** | Slots marked `slot_type=MemberAccess` cannot be double-sold to non-members |
| **Pricing** | Resolved at booking creation: `Category × MembershipStatus × BookingType` |
| **Price immutability** | Booking row stores its own price snapshot; schema changes don't touch old bookings |

**Statuses:** Available → Confirmed → Completed (or Cancelled, NoShow).

---

### 4.4 **Membership** (MembershipController)

**Responsibility:** Manage membership plans, applications, document verification, and activation.

| Entity | Purpose |
|--------|---------|
| **MembershipPlan** | `plan_id`, `type` (Gymnasium or Golf), `eligible_categories[]`, `duration_months`, `base_price` |
| **MembershipApplication** | Submitted → UnderReview → Approved → Pending Payment → Active |
| **Document** | CNIC, medical form, etc.; submitted digitally, verified by Chief (Submitted → Verified or Rejected) |
| **Membership** | Final entity; user must approve application → pay → then `Status = Active` |

**Key Flow:**
1. Customer submits application + uploads documents.
2. Chief reviews & verifies documents → clicks Approve.
3. Approval triggers Online payment creation.
4. Customer completes payment → `Membership.Status = Active` + `StartDate`/`ExpiryDate` stamped.

**Renewal:** 3-day grace period with retained access; no doc resubmission required.

---

### 4.5 **Family Membership** (MembershipController)

**Responsibility:** Add family members (Son/Daughter/Wife/Parent) to active primary membership.

**Rules:**
- Only CPO/Sailor (Bachelor) and Officer (Master) can add family.
- Each family member gets own member ID card & status.
- Must have primary membership `Status = Active` to add family.
- Civilian cannot have family membership.

---

### 4.6 **Payments** (PaymentsController, PaymentGatewayService)

**Responsibility:** Handle both Cash and Online payments for bookings & memberships.

| Method | Flow |
|--------|------|
| **Cash** | Staff/Chief records directly; `Status = Completed` immediately; no refund machinery in MVP |
| **Online (SIMULATED)** | Customer initiates → gateway simulator creates `Pending` payment → customer completes at `/Payments/Pay/{id}` → `Status = Completed` or `Failed` |

**Payment Row:** One row per booking/membership payment; `reference_type` + `reference_id` links it to the entity.

**State Machine:** `Pending → Completed` (success) or `Pending → Failed` (customer can retry, creates new `Pending` row).

---

### 4.7 **Admin Hierarchy** (StaffController, ChiefController, SoSportsController)

#### **S/O Sports (Head of Sports)** [SoSoportsController, `AdminRole.SoSports`]
- System-wide oversight: Facilities, Listings, Members, Memberships, all Bookings.
- Create Chief accounts (with forced password change).
- View Attendance logs (real staff check-in/out by facility/date).
- View Revenue reports (6-month Cash + Online trend).
- View Audit logs (all sensitive actions system-wide).

#### **Chief** [ChiefController, `AdminRole.Chief`]
- Own-facility scope: listings, pricing, time slots, staff assignments.
- Membership application approval + document verification.
- Create/assign Staff to specific listings.
- Scoped booking view (own facility only).
- Cannot edit another facility or approve another Chief's applications.

#### **Staff** [StaffController, `AdminRole.Staff`]
- Assigned-listing scope: can only see & manage assigned listings.
- Create offline (Cash) bookings on behalf of members.
- Search active members & verify membership (read-only, no approve power).
- Self check-in/check-out (Attendance entity, one row per day).
- View own attendance history.

**Scope enforcement:** Every endpoint re-fetches and validates the authenticated admin's role + scope server-side.

---

### 4.8 **Audit Trail** (AuditService, SoSportsController)

**Logged Actions:**
- Chief/Staff account creation
- Staff listing assignment
- Document verification (Submitted → Verified/Rejected)
- Membership application approve/reject
- Offline cash bookings
- Customer booking cancellations
- Listing time-slot add/toggle
- Booking/membership payment completion

**Immutable:** Audit rows are append-only; Head of Sports can view but not edit. Historical actor names are preserved verbatim ("Default S/O Sports (SoSports)").

---

### 4.9 **Attendance** (StaffController)

**Responsibility:** Track staff presence.

| Entity | Usage |
|--------|-------|
| **Attendance** | `attendance_id`, `staff_id`, `date`, `check_in`, `check_out` |

Staff self-records check-in/out times. Used for Head of Sports' "Staff Present Today" stat. Source field anticipates future biometric integration (still "manual-prototype").

---

## 5. Database Schema (PostgreSQL)

### Entity Relationships (Simplified)

```
User (customer)
  ├─ FamilyMember (one-to-many, Bachelor/Master only)
  ├─ Membership (one-to-many, can have Gymnasium + Golf)
  ├─ Booking (one-to-many)
  ├─ Payment (one-to-many)
  └─ MembershipApplication (one-to-many)

AdminAccount
  ├─ Facility (Chief role, one-to-many)
  ├─ StaffListingPermission (Staff role)
  └─ Attendance (Staff role)

Facility
  ├─ Chief (AdminAccount, nullable)
  ├─ Listing (one-to-many)
  └─ MembershipAccess (Gymnasium spans 2 facilities)

Listing
  ├─ Booking (one-to-many)
  ├─ ListingTimeSlot (one-to-many, Chief-editable)
  ├─ Pricing (one-to-many per category/membership/type)
  └─ StaffListingPermission (one-to-many)

Membership
  ├─ MembershipApplication (one-to-one, predecessor)
  ├─ Payment (one-to-one)
  ├─ FamilyMember (one-to-many, if primary is active)
  └─ Booking (one-to-many family-member bookings)

Payment
  └─ reference_id → Booking or Membership
```

### Core Tables

| Table | Columns | Key Notes |
|-------|---------|-----------|
| **users** | `user_id`, `category` (CpoSailor/Officer/Civilian), `p_number`, `name`, `email`, `password_hash`, `status`, `created_at` | Customer accounts only |
| **admin_accounts** | `admin_id`, `role` (SoSports/Chief/Staff), `email`, `password_hash`, `must_change_password`, `status` | Internal only, no public signup |
| **facilities** | `facility_id`, `name`, `chief_id` (FK, nullable), `status` | 3 rows (Gymnasium, Squash/Outdoor, Golf) |
| **listings** | `listing_id`, `facility_id` (FK), `name`, `capacity`, `status` | 17 rows across 3 facilities |
| **listing_time_slots** | `slot_id`, `listing_id` (FK), `day_of_week`, `start_time`, `end_time`, `slot_type`, `is_active` | Chief-editable, never deleted (soft toggle) |
| **pricing** | `pricing_id`, `listing_id` (FK), `user_category`, `membership_status`, `booking_type`, `price`, `effective_from` | Configurable by facility/listing/category/membership |
| **memberships** | `membership_id`, `user_id` or `family_member_id` (FK), `plan_id` (FK), `member_id_code`, `start_date`, `expiry_date`, `status` | `Status` = Pending/Active/Expired/Grace/Rejected |
| **membership_plans** | `plan_id`, `type` (Gymnasium/Golf), `eligible_categories`, `duration_months`, `base_price` | 2 plans |
| **membership_applications** | `application_id`, `user_id` (FK), `plan_id` (FK), `status`, `reviewed_by` (FK Chief, nullable), `reviewed_at` | Status = Submitted/UnderReview/Approved/Rejected |
| **documents** | `document_id`, `application_id` (FK), `type`, `submission_status`, `verification_status`, `verified_by` (FK), `verified_at` | Uploaded by customer, verified by Chief |
| **bookings** | `booking_id`, `user_id` or `family_member_id` (FK), `listing_id` (FK), `date`, `start_time`, `end_time`, `category`, `booking_type`, `price` (snapshot), `status`, `created_by`, `created_at` | Status = Available/Confirmed/Completed/Cancelled/NoShow |
| **payments** | `payment_id`, `user_id` (FK), `reference_type` (booking/membership), `reference_id`, `amount`, `method` (online/cash), `status`, `gateway_reference`, `recorded_by` (FK, nullable for online), `created_at` | Status = Pending/Completed/Failed |
| **family_members** | `family_member_id`, `primary_user_id` (FK), `name`, `relationship` (Son/Daughter/Wife/Parent), `member_card_id`, `status`, `created_at` | Linked to primary membership |
| **staff** | `staff_id`, `admin_id` (FK), `chief_id` (FK), `facility_id` (FK), `status` | Staff instance with facility/chief scope |
| **staff_listing_permissions** | `staff_id` (FK), `listing_id` (FK), `permission_status` | Which staff can manage which listings |
| **attendance** | `attendance_id`, `staff_id` (FK), `date`, `check_in`, `check_out` | Staff check-in/out tracking |
| **audit_logs** | `audit_id`, `actor_id`, `actor_role`, `action`, `entity_type`, `entity_id`, `timestamp`, `previous_state`, `new_state` | Immutable append-only log |

---

## 6. Development Workflow & Key Commands

### Initial Setup

```bash
# Clone repo
git clone https://github.com/pitchcraftmotions-maker/NRC-SPORTS-A.git
cd NRC-SPORTS-A

# Install backend dependencies (NuGet)
# No explicit install needed; dotnet restore runs automatically

# Install frontend dependencies (npm)
cd src/SportsFacilities.Web
npm install

# Store PostgreSQL connection string locally (non-tracked)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=nrc_sports;User ID=postgres;Password=..."

# Apply database migrations
dotnet ef database update
```

### Daily Development

```bash
# Option 1: Hot-reload mode (best for design work)
cd src/SportsFacilities.Web
npm run build       # Compile CSS/JS once
dotnet watch run    # Server + auto-restart on .cs/.cshtml changes

# Option 2: Standard run
dotnet run

# Browser: http://localhost:5000 (or port in launchSettings.json)
```

### Building & Testing

```bash
# Compile C# (no auto-check for Razor views)
dotnet build

# Type-check (if configured)
# (Not currently set up; would need to add test project)
```

### Database Migrations (After schema changes)

```bash
# Create a new migration
dotnet ef migrations add DescriptiveNameHere

# Apply pending migrations
dotnet ef database update

# Rollback one migration
dotnet ef database update [previous-migration-name]
```

### Git & Collaboration

```bash
# Create feature branch
git checkout -b feature/my-feature

# Make changes & commit
git add .
git commit -m "Description of changes"

# Push to remote
git push -u origin feature/my-feature

# Create PR via GitHub CLI
gh pr create --title "Short title" --body "Description..."

# Merge after review
gh pr merge --squash

# Keep local main up to date
git checkout main
git pull origin main
```

---

## 7. Design System & Branding

### Design Tokens (ClientApp/styles/site.scss)

```scss
// Colors (Navy/Gold palette)
$color-navy-deep:    #0a1f3e;      // Primary navy
$color-gold:         #d4af37;      // Accent gold
$color-text-primary: #1a1a1a;      // Headings
$color-text-body:    #333333;      // Body text
$color-border:       #e0e0e0;      // Subtle borders
$color-success:      #28a745;      // Status colors
$color-danger:       #dc3545;

// Typography
$font-body:          'Inter', sans-serif;
$font-heading:       'Cormorant Garamond', serif;
$font-size-body:     16px;
$font-size-heading:  32px; // Headings (scales down by type)

// Bootstrap overrides
$primary:   $color-navy-deep;
$secondary: $color-gold;
// ...
```

### Custom Component Library (Tag Helpers)

Instead of raw HTML `<button>`, use semantic Razor tags that output styled components:

```html
<!-- Usage in views -->
<sf-button class="btn-gold" asp-controller="Booking" asp-action="Create">
    Book Now
</sf-button>

<!-- Renders as -->
<button class="btn btn-primary btn-gold">Book Now</button>
```

**Available helpers:**
- `<sf-button>` → button with variants (primary, gold, outline)
- `<sf-card>` → card container
- `<sf-input>` → input field with label/validation
- `<sf-select>` → dropdown with options
- `<sf-modal>` → modal dialog
- `<sf-status-badge>` → inline status label (Active, Pending, Expired, etc.)

### Pages Using Design System

**Already redesigned (navy/gold, Cormorant headings, Inter body):**
- Landing page (`Home/Index.cshtml`)
- Navbar (`_Navbar.cshtml`)
- Footer (`_Footer.cshtml`)

**Still pending (stock Bootstrap defaults):**
- All inner dashboards (Customer, Admin, Booking, Membership, etc.)
- Admin-only pages (Chief, S/O Sports, Staff dashboards)

---

## 8. Current Status & Completion

### ✅ All 16 Phases Implemented

| Phase | Feature | Status | Notes |
|-------|---------|--------|-------|
| 0 | Repo audit | ✅ Complete | Structure, tech stack, conventions documented |
| 1 | Foundation | ✅ Complete | .NET 10 scaffold, DI, auth policies |
| 2 | Design system | ✅ Complete | Tag helpers, design tokens, navy/gold palette |
| 3 | Landing page | ✅ Complete | Hero, stats (real DB counts), registration cards, about section |
| 4 | Authentication | ✅ Complete | Signup (3 flows), login, password change, session mgmt |
| 5 | Customer dashboard | ✅ Complete | Role-aware nav, profile, booking/membership shortcuts |
| 6 | Facilities discovery | ✅ Complete | Facility & listing browse, availability display |
| 7 | Booking | ✅ Complete | Date/slot selection, 24h cancellation, pricing logic |
| 8 | Membership | ✅ Complete | Plan discovery, application, document upload, approval flow |
| 9 | Family membership | ✅ Complete | Add/view family members (Bachelor/Master only) |
| 10 | Payments & history | ✅ Complete | Online (simulated) + Cash methods, full state machine |
| 11 | Staff module | ✅ Complete | Dashboard, offline booking, member search, check-in/out |
| 12 | Chief module | ✅ Complete | Facility dashboard, listing edit, staff mgmt, doc verification |
| 13 | S/O Sports module | ✅ Complete | System-wide dashboards, attendance, reports, audit logs |
| 14 | Authorization | ✅ Complete | Backend role re-verification, scope enforcement |
| 15 | Email/payment | ⚠️ Simulated | Email → console mock; Payment gateway → local simulator |
| 16 | Testing & polish | ✅ Complete | Responsive, cross-browser, live verified |

### 🎨 Design Status

| Area | Status | Notes |
|------|--------|-------|
| Landing page + shared chrome | ✅ Designed | Navy/gold, crest, real stats, ported from reference project |
| Inner dashboards | ⚠️ Pending | Stock Bootstrap; visual sweep deferred to separate session |
| Admin consoles | ⚠️ Pending | Same as above |
| Tag helpers (design system) | ✅ Functional | Ready for component redesign pass; `.btn-gold` added |

### 🔧 Deliberately Simulated (Not Gaps)

| Feature | Simulation | Real Integration | Timeline |
|---------|-----------|-------------------|----------|
| Payment gateway | `PaymentGatewayService.cs`, in-process state machine | Stripe/payment provider API | Deferred to v2.0 |
| Email delivery | `MockEmailSender`, outputs to console | Real SMTP provider | Deferred to v2.0 |
| Biometric attendance | Manual staff check-in/out UI | Biometric scanner integration | Explicitly deferred per spec |

---

## 9. Test Accounts (Local Dev Database)

All passwords: **`Test1234!`**

### Admin Accounts
| Email | Role | Facility | Notes |
|-------|------|----------|-------|
| `head@example.com` | S/O Sports | System-wide | Default account, verified to work after naval rebrand |
| `bilal.ahmed@example.com` | Chief | Gymnasium | Manages Gym facility |
| `hina.rana@example.com` | Chief | Squash & Outdoor Sports | Manages Squash facility |
| `usman.tariq@example.com` | Chief | Golf | Created this session (was missing before) |
| `sara.malik@example.com` | Staff | Badminton + Gym | Created by Bilal (Gym Chief) |

### Customer Accounts
| Email | Category | Membership | Notes |
|-------|----------|-----------|-------|
| `ayesha.khan@example.com` | CPO/Sailor | Active Gymnasium | Has family member, tested full payment flow |
| `test.outsider@example.com` | Civilian | Active Gymnasium | No family, no P-number |
| `fatima.sheikh@example.com` | Officer | Active Golf | Approved & paid this session |
| `naval.test.sailor@example.com` | CPO/Sailor | None | Registered to verify naval rebrand |
| `rename.test.sailor@example.com` | CPO/Sailor | None | Registered in display-pass phase of rebrand |

---

## 10. Known Limitations & Placeholders

### Intentional MVP Limitations (Per Spec)

- **Golf Booking:** Facility exists but bookings not implemented (info-only, per spec).
- **Individual court modeling:** Not implemented; capacity is facility-level (gym-style).
- **Bucket inventory:** Not modeled.
- **Biometric integration:** Placeholder in `Attendance.Source` field only.
- **Advanced refunds/reconciliation:** Cash refund is manual (Chief notes, no automated machinery).
- **Advanced cancellation policy:** Only 24h cutoff; no sliding-scale or exception flow.
- **Advanced notifications:** Console-mock email only; no SMS, push, or real delivery.
- **Detailed accounting/analytics:** System-wide revenue only; no per-facility P&L, cost analysis, etc.

### Fabricated Placeholders

- **Pricing:** Round numbers (PKR 500/5000/8000); no real prices from source docs.
- **Contact numbers:** Helpline section has placeholder numbers (marked in comments).

### Known Gaps (Not MVP, But Flagged)

- **Rate limiting / login brute-force protection:** Not implemented; could be added to login policy.
- **Session timeout:** Not explicitly configured; inherits ASP.NET Core defaults.
- **Concurrent-booking 5-second window:** Implemented as first-write-wins via DB transaction; no distributed lock.

---

## 11. Next Steps & Future Roadmap

### Immediate (Before Shipping v1.0)

1. **Real payment gateway** (Stripe, JazzCash, etc.) — replace `PaymentGatewayService` simulator.
2. **Real email delivery** (SendGrid, AWS SES, etc.) — replace `MockEmailSender`.
3. **Security audit** — pen-test auth, authorization, input validation.
4. **Load testing** — concurrent bookings, concurrent-payment edge cases.

### Near-term (v1.1 & v1.2)

1. **Visual redesign pass** — extend navy/gold/Cormorant system to all inner dashboards + admin consoles.
2. **Mobile responsiveness** — full-site mobile test; improve touch targets for staff workflows.
3. **Advanced reporting** — per-facility revenue, member acquisition, booking trends.
4. **Biometric integration** — replace manual attendance with scanner data.

### Medium-term (v2.0+)

1. **Individual court/resource allocation** — model courts as separate bookable units.
2. **Golf booking engine** — real Golf bookings with golf-specific pricing/capacity.
3. **Advanced refunds** — automated refund state machine, partial refunds, dispute resolution.
4. **API layer** — REST/GraphQL for mobile apps or third-party integrations.
5. **Audit analytics** — visualize who did what when; compliance reports.

---

## 12. References & Documentation

| Document | Purpose | Location |
|----------|---------|----------|
| **Architecture Checkpoint** | 16-phase plan, DB schema, API shape, design principles | `Dev-Docs/architecture-checkpoint.md` |
| **Progress Log** | Session-by-session development record, test accounts, current status | `Dev-Docs/progress-log.md` |
| **This file** | Technical overview, tech stack, project structure, current status | `Dev-Docs/SYSTEM-OVERVIEW.md` |
| **Source Spec** | Original 56-section system requirements | Referenced in `Dev-Docs/` (pasted markdown) |
| **PlantUML Diagrams** | ER diagram, module architecture, deployment topology | Referenced in source documents |

---

## 13. FAQ & Troubleshooting

### Q: How do I reset a test account password?

**A:** Generate a password hash and update the DB directly (see progress-log.md for steps).

### Q: Why does my Chief see no membership applications?

**A:** Verify the Chief's `facility_id` matches the membership's plan type's facility. If a facility has no Chief (`chief_id = NULL`), applications for that facility won't appear in any Chief's queue.

### Q: Can a Civilian have family members?

**A:** No. Only CPO/Sailor (Bachelor) and Officer (Master) categories can add family. The backend enforces this via `CustomerCategory` enum checks.

### Q: How is the 5-second concurrent-booking window enforced?

**A:** First transaction to reserve the slot wins; loser gets a slot-unavailable error. Implemented via DB transaction isolation, not a distributed lock.

### Q: Why is my payment still Pending?

**A:** Online payments start as Pending and require customer action at `/Payments/Pay/{id}` to Completed or Failed. Refreshing the page won't auto-complete; only customer action changes status.

### Q: How do I add a Chief to the Golf facility?

**A:** Use S/O Sports account → Create Chief with `facility_id = Golf`. Golf Chief can then review Golf membership applications.

---

## 14. Contact & Support

- **Developer:** PitchCraft (GitHub user: `pitchcraftmotions-maker`)
- **Repository:** https://github.com/pitchcraftmotions-maker/NRC-SPORTS-A (private)
- **Project Owner Email:** dr.azeem.ilyas@gmail.com
- **Local Environment:** Windows 11 Pro, PostgreSQL 18, .NET 10, VS Code/Visual Studio

---

**Document Version:** 1.0  
**Last Updated:** 2026-08-13  
**Next Review:** After next feature phase or external audit

