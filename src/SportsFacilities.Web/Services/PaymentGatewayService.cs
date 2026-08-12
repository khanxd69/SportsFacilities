using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Services;

// Dev-Docs Phase 10/15 — online payment gateway. Explicit product decision: build a genuinely
// functional Pending -> Completed/Failed payment flow now (real Payment rows, real state
// transitions consumed by PaymentsController and Bookings/Memberships), without wiring a real
// external gateway, so the prototype's money flow is real end to end.
//
// SIMULATED GATEWAY — prototype only, no real money moves anywhere in this class.
// v2/MVP TODO: replace CompleteAsync's body with a real gateway SDK call (e.g. Stripe
// PaymentIntents, or a local bank's payment API), move the success/failure transition into a
// webhook/callback handler instead of resolving synchronously from a user click in
// PaymentsController, and store the real provider's transaction id in Payment.GatewayReference
// instead of the "SIM-" placeholder below.
public class PaymentGatewayService(ApplicationDbContext db)
{
    public async Task<Payment> InitiateAsync(int userId, PaymentReferenceType referenceType, int referenceId, decimal amount)
    {
        var payment = new Payment
        {
            UserId = userId,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Amount = amount,
            Method = PaymentMethod.Online,
            Status = PaymentStatus.Pending
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        return payment;
    }

    // SIMULATED GATEWAY — see class comment. Always "succeeds" since there's no real provider
    // to fail against; a real integration would branch on the provider's response here instead.
    public async Task CompleteAsync(Payment payment)
    {
        payment.Status = PaymentStatus.Completed;
        payment.GatewayReference = $"SIM-{Guid.NewGuid():N}";
        await db.SaveChangesAsync();
    }

    public async Task FailAsync(Payment payment)
    {
        payment.Status = PaymentStatus.Failed;
        await db.SaveChangesAsync();
    }
}
