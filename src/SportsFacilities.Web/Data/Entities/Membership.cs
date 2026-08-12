using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §31/§48. No rows are created here in Phase 8 — a Membership only exists once an
// application is approved and paid for (§28), and that approval action doesn't exist until
// Phase 12 (Chief) / requires Phase 10 (Payments). The entity exists now so Phase 9-10 don't
// need a schema rewrite (§53).
public class Membership
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int PlanId { get; set; }
    public MembershipPlan? Plan { get; set; }

    // Permanent, system-generated, format "MEM-000102" (§31).
    public required string MemberIdCode { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public MembershipStatus Status { get; set; } = MembershipStatus.Pending;

    // Family membership is Bachelor/Master only (§6A.3) — set when the plan/category qualify.
    public bool IsFamilyEnabled { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
