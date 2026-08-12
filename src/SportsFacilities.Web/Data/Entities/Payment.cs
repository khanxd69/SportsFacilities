using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §42/§48. Only Cash payments are actually created right now (by Staff/Chief
// recording an offline transaction, §19/§20) — Online requires the real gateway that's
// Phase 10, explicitly deferred. Existing self-service Bookings/Memberships (created before
// this entity existed) have no Payment row; that gap is intentional, not backfilled here.
public class Payment
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public required PaymentReferenceType ReferenceType { get; set; }
    public required int ReferenceId { get; set; }

    public required decimal Amount { get; set; }
    public required PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;
    public string? GatewayReference { get; set; }

    // Who recorded a cash payment — required for Cash (§42 "Recorded by"), null for Online.
    public int? RecordedByAdminId { get; set; }
    public AdminAccount? RecordedByAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
