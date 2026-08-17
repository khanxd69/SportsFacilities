# Design System v2 — Inner App (Post-Login) Direction Proposal

Status: **implemented and live, all 6 phases complete (2026-08-14)**. This document is now the reference spec for the shipped design — see `progress-log.md`'s "Inner-app redesign — Ops Console" section for the phase-by-phase implementation record and live-verification notes.

## Scope

- **Frozen, not touched by this document or the work it describes**: `Views/Home/Index.cshtml` (landing page), `_Navbar.cshtml`, `_Footer.cshtml`, `_Fonts.cshtml`, and the Bootstrap variable overrides at the top of `ClientApp/styles/site.scss` (`$navy-*`, `$gold*`, `$primary`, etc.). These stay pixel-identical.
- **In scope**: everything rendered inside `_CustomerLayout.cshtml` and `_AdminLayout.cshtml` once a user is logged in — customer dashboard/bookings/memberships/family/payments, and all three admin consoles (Chief, S/O Sports, Staff).

## Audit — what currently reads as generic/unfinished

A few things worth naming before proposing a fix, because they explain *why* a token swap alone wouldn't be enough:

1. **The inner app already accidentally inherits the landing brand, inconsistently.** `$primary` is a global Bootstrap variable, so `<sf-button variant="primary">` on the Chief dashboard already renders navy — but the admin top bar is a literal `bg-dark` (near-black, not navy), and badges use Bootstrap's own semantic colors. Three unrelated colors are already on one screen (Chief dashboard: navy button, black navbar, default badge colors) with no one having decided that on purpose.
2. **Headings inherit landing's serif rule sitewide.** `h1, h2, h3 { font-family: Cormorant Garamond }` is global, not landing-scoped — so "Welcome, Ahmed" on the customer dashboard renders in the same ceremonial serif as the landing hero, which doesn't suit a data-dense console screen.
3. **Sidebars are literal Bootstrap `.list-group`** — text-only links, no icons, no indication of which page is current, and several items are dead `href="#"` links for unbuilt features (`Chief`'s "My Facility"/"Bookings"/"Attendance"/"Reports", `SoSports`'s "Staff", `Staff`'s "Upcoming Bookings") styled identically to real links except for a faint `.disabled` class.
4. **Cards are the generic Bootstrap default** (`CardTagHelper.cs`): white background, hairline border, default shadow, `card-title`/`card-subtitle`. Every dashboard (`Dashboard/Index`, `Chief/Index`, and by the same pattern `SoSports/Index`, `Staff/Index`) lays them out as an equal-width 2-column row — the exact "three-equal-card-row" pattern the redesign audit flags as the most generic AI/Bootstrap layout, just at 2 columns instead of 3.
5. **No hierarchy for numbers.** `Chief/Index`'s pending-applications count is `<p class="fs-3">3</p>` — a plain paragraph, not a stat treatment — and nowhere in the app is `font-variant-numeric: tabular-nums` used, even though Reports/Attendance/dashboards are full of columns of numbers.
6. **No hover/active/focus polish beyond Bootstrap defaults**, no designed empty states (`"You don't have any upcoming bookings."` is a plain muted sentence), no icons anywhere in the admin/customer chrome.

## Proposed direction: "Ops Console"

The landing page is a ceremonial, public-facing naval identity (navy/gold/serif). The inner app is a working tool — bookings, approvals, attendance, revenue, audit trail — used daily by Chiefs, Staff, and S/O Sports. It should read as a confident operations console, not an extension of the ceremonial brand and not stock Bootstrap. One new accent, one new neutral family, one new heading face, all scoped so they never touch the landing page (see the Implementation note at the end).

### Color

| Token | Hex | Role |
|---|---|---|
| `--app-bg` | `#f5f6f2` | Page background — warm-neutral, not cool blue-gray like the landing `$bg`, not stark white |
| `--app-surface` | `#ffffff` | Card/panel surface |
| `--app-surface-sunken` | `#eceee8` | Recessed areas (table stripes, sidebar) |
| `--app-ink` | `#1b2019` | Primary text — warm near-black, not pure `#000` |
| `--app-muted` | `#666f61` | Secondary text — warm gray, one consistent hue family |
| `--app-line` | `#dcdfd6` | Borders/dividers |
| `--app-accent` | `#0d6e5c` | Signal teal — the one accent color for this whole layer. Deliberately not navy, not gold: a clean break from the ceremonial identity |
| `--app-accent-soft` | `#e1f0eb` | Accent tint for active states, chip backgrounds |
| `--app-sidebar` | `#161a17` | The app-shell's own dark rail — intentionally chosen (not the landing's `bg-dark` default, not navy) |
| success / warning / danger | `#1c7a4d` / `#946a13` / `#b03a34` | Kept semantically close to current values on purpose — status meaning (paid/pending/failed) should stay recognizable. These are **semantic**, separate from the one accent color above; they never get used for anything but status |

Rationale for teal over "just extend navy/gold": you explicitly asked for a genuinely different language, and gold is a public/ceremonial accent — reusing it inside the operational tool would blur the line the whole exercise is trying to draw.

### Typography

- **Headings/nav labels**: propose **Outfit** (geometric grotesk, distinct character, good weight range) in place of the inherited Cormorant Garamond — the console needs presence without ceremony. Loaded the same way Cormorant/Inter are today, via `_Fonts.cshtml`'s existing Google Fonts pattern (not re-touching that file itself; a parallel include scoped to the app-shell layouts).
- **Body/data**: keep **Inter** — it's already the project's body face, already loaded, and works well for dense UI text. Not a default-by-omission; a deliberate "don't replace what already works" call.
- **Numbers**: `font-variant-numeric: tabular-nums` applied wherever digits stack in columns — stat counts, Reports revenue table, Attendance.
- Weight range: 500/600 introduced for card titles and nav labels, not just 400/700.

### Layout & shell

- **Top bar**: slim, shows the current role + org mark + user menu — replaces the literal `bg-dark` "Sports Facilities Admin — S/O Sports" bar.
- **Sidebar**: dark (`--app-sidebar`), icon + label nav items instead of a plain `.list-group`, grouped under small uppercase section labels, current page marked with a left accent bar + tinted background (not just a class swap). Not-yet-built items get a visually distinct "planned" treatment (muted, small tag) instead of looking like a broken link.
- **Dashboards**: replace the uniform equal-width 2-card row with an asymmetric grid — one primary panel (the thing this role most needs to act on: pending applications for Chief, staff-present-today for S/O Sports) sized larger, supporting panels smaller. Content gets a `max-width` constraint inside the content pane instead of stretching full-bleed.
- **Cards**: background-tint elevation instead of border+shadow-by-default; consistent padding scale.
- **Status chips**: soft-fill rounded rectangles instead of hard Bootstrap pill badges — same semantic color logic already in `StatusBadgeTagHelper.cs`, new visual treatment only.
- **Icons**: one consistent icon set for sidebar/nav/empty-states (Bootstrap Icons — self-hostable via the existing npm pipeline, no new CDN dependency, consistent stroke weight).

## Implementation note (how this avoids touching the landing page)

All of the above lives in a new `ClientApp/styles/_app-shell.scss` partial, scoped under a wrapper class applied only by `_AdminLayout.cshtml`/`_CustomerLayout.cshtml`. It does not change any existing Bootstrap variable (`$primary` etc. stay navy for the landing page's own use of `.btn-primary`/`.navbar`). Tag Helpers (`sf-button`, `sf-card`, `sf-input`, `sf-select`, `sf-modal`, `sf-status-badge`) gain a second class output used only inside that wrapper. Full detail in the approved implementation plan.

## Status

All 6 phases of the rollout plan are complete and live-verified — foundation (tokens/Tag Helpers/layouts), the full customer app, and all three admin consoles. See `progress-log.md` for the phase-by-phase record.
