using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §15/§48. FamilyMemberId is intentionally absent — FamilyMember doesn't exist until
// Phase 9, and adding a nullable FK column later is a small additive migration, not a rewrite
// (§53). CreatedById is null for a customer's own self-booking; it's populated once Staff
// offline booking (Phase 11) starts creating bookings on a customer's behalf.
public class Booking
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int ListingId { get; set; }
    public Listing? Listing { get; set; }

    public required DateOnly Date { get; set; }
    public required TimeOnly StartTime { get; set; }
    public required TimeOnly EndTime { get; set; }

    // Snapshot at booking time — category never changes for an account (§54.33) but is kept
    // here anyway to match the spec's Booking field list and avoid a join for reporting.
    public required CustomerCategory UserCategory { get; set; }
    public required BookingType BookingType { get; set; }
    public required decimal Price { get; set; }

    public required BookingStatus Status { get; set; }

    public int? CreatedById { get; set; }
    public AdminAccount? CreatedByAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
