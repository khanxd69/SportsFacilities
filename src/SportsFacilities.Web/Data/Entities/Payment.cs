using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §42/§48. Cash payments are created by Staff/Chief recording an offline transaction
// (§19/§20). Online payments are created for self-service Bookings/Memberships via the
// SIMULATED GATEWAY (Services/PaymentGatewayService.cs) — no real external gateway is wired
// up, per explicit product decision, but the Pending -> Completed/Failed state machine here is
// real. Records created before this entity/the Online path existed have no Payment row and
// were never backfilled.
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
