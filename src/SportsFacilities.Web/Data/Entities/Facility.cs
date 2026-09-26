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

    // Same-named listing rows can exist in an already-populated database (nothing in the
    // application creates listings after the one-time DbSeeder run, so they only ever arrive
    // from outside it). Rendering the raw collection would then show the same court twice on
    // every facilities/membership page, so the customer-facing views read this instead: one
    // row per name, preferring the active one and the lowest Id. The Chief/S-O Sports listing
    // screens keep using Listings so duplicates stay visible (and editable) for cleanup.
    [NotMapped]
    public IReadOnlyList<Listing> UniqueListings => Listings
        .GroupBy(l => l.Name.Trim(), StringComparer.OrdinalIgnoreCase)
        .Select(g => g.OrderByDescending(l => l.IsActive).ThenBy(l => l.Id).First())
        .ToList();
}
