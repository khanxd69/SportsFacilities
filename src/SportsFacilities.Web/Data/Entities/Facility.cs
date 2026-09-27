using System.ComponentModel.DataAnnotations.Schema;
using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §4/§48 — exactly 3 facilities, non-negotiable (§54.1). ChiefAccountId is nullable
// because Chief accounts don't exist until Phase 12 (Head of Sports creates them) — the FK
// is added now so the relationship in §48 doesn't force a later rewrite (§53).
public class Facility
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }

    // Dev-Docs §5/§54.6-7 — Gymnasium Membership covers Gymnasium + Squash/Outdoor Sports;
    // Golf Membership covers Golf only.
    public required MembershipType CoveredByMembership { get; set; }

    public int? ChiefAccountId { get; set; }
    public AdminAccount? ChiefAccount { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Listing> Listings { get; set; } = [];

    // "Padel Court" and "Padel" are two listing rows (Dev-Docs §4/§5, seeded in
    // DbSeeder.SeedFacilitiesAndListings) for one and the same physical padel court, so before
    // this rule every customer-facing page offered the identical court twice — once as "Padel"
    // and once as "Padel Court" — with two Book Now buttons for the same booking. The name-based
    // de-duplication below could never collapse them because the two names differ.
    //
    // This is a read-layer correction, deliberately NOT a database edit: the duplicate row may
    // already carry Pricing, ListingTimeSlot and Booking children, and the seeder only runs on an
    // empty database, so neither deleting the row nor editing the seeder would repair an
    // already-populated database. Filtering here fixes new and existing databases identically.
    //
    // Only the customer-facing surfaces read UniqueListings, so the row is hidden exactly where
    // the duplication was visible. The Chief/S-O Sports listing screens keep using Listings, so
    // the duplicate stays visible and editable there for the facility owner to retire properly.
    // The first entry of each group is the canonical name that customers see; every later entry
    // is a duplicate of that same real facility and is not offered.
    private static readonly string[][] DuplicateFacilityAliases =
    [
        ["Padel Court", "Padel"]
    ];

    // True when a listing name is a known duplicate of another listing of the same real facility.
    // Unrecognised names (including null/blank) return false, so the only listings affected are
    // the explicitly grouped duplicates. The booking entry points in BookingsController check this
    // too, so a hidden row cannot be booked by pasting its id into the URL.
    public static bool IsSupersededAlias(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && DuplicateFacilityAliases.Any(group => group.Skip(1).Contains(name.Trim(), StringComparer.OrdinalIgnoreCase));

    // Same-named listing rows can exist in an already-populated database (nothing in the
    // application creates listings after the one-time DbSeeder run, so they only ever arrive
    // from outside it). Rendering the raw collection would then show the same court twice on
    // every facilities/membership page, so the customer-facing views read this instead: one
    // row per name, preferring the active one and the lowest Id. The Chief/S-O Sports listing
    // screens keep using Listings so duplicates stay visible (and editable) for cleanup.
    [NotMapped]
    public IReadOnlyList<Listing> UniqueListings => Listings
        .Where(l => !IsSupersededAlias(l.Name))
        .GroupBy(l => l.Name.Trim(), StringComparer.OrdinalIgnoreCase)
        .Select(g => g.OrderByDescending(l => l.IsActive).ThenBy(l => l.Id).First())
        .ToList();
}
