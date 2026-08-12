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
}
