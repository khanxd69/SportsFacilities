using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §12/§48/architecture-checkpoint.md §10.3 — pricing configurable by listing,
// user category, and membership status. IsMemberPrice exists for schema completeness per
// the spec's 6-combination pricing table, but no row currently has it true: real Memberships
// don't exist yet (Phase 8/9), so nobody in the system can qualify for member pricing.
// A new Booking always resolves against the current Pricing row; past Bookings keep their
// own Price snapshot regardless of later Pricing changes (§46, §54.28).
public class Pricing
{
    public int Id { get; set; }
    public int ListingId { get; set; }
    public Listing? Listing { get; set; }

    public required CustomerCategory Category { get; set; }
    public bool IsMemberPrice { get; set; }
    public required decimal Price { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
}
