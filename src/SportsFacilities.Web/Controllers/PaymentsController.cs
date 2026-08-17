using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Phase 10/15's payment half — see Services/PaymentGatewayService.cs for the SIMULATED
// GATEWAY note. Completing/cancelling a Pending Payment here is the only thing that moves an
// Online Booking/Membership payment out of Pending; a real gateway would replace "Complete"
// with a webhook handler instead of a user-clicked button.
[Authorize(Policy = AuthPolicies.Customer)]
[AppShell]
public class PaymentsController(ApplicationDbContext db, PaymentGatewayService gateway, AuditService audit) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Pay(int id)
    {
        var payment = await GetOwnedPendingPaymentAsync(id);
        if (payment is null)
        {
            return NotFound();
        }

        ViewBag.Description = await DescribeAsync(payment);
        return View(payment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var payment = await GetOwnedPendingPaymentAsync(id);
        if (payment is null)
        {
            return NotFound();
        }

        await gateway.CompleteAsync(payment);

        if (payment.ReferenceType == PaymentReferenceType.Membership)
        {
            var membership = await db.Memberships.Include(m => m.Plan).FirstAsync(m => m.Id == payment.ReferenceId);
            membership.Status = MembershipStatus.Active;
            membership.StartDate = DateOnly.FromDateTime(DateTime.Today);
            membership.ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(membership.Plan!.DurationMonths));
            await db.SaveChangesAsync();
            await audit.LogAsync(User, "MembershipPaymentCompleted", "Membership", membership.Id,
                previousState: "Pending", newState: "Active");

            TempData["MembershipApplied"] = true;
            return RedirectToAction("Index", "Memberships");
        }

        var booking = await db.Bookings.FirstAsync(b => b.Id == payment.ReferenceId);
        await audit.LogAsync(User, "BookingPaymentCompleted", "Booking", booking.Id,
            previousState: "Pending", newState: "Completed");
        return RedirectToAction("Confirmation", "Bookings", new { id = booking.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelPayment(int id)
    {
        var payment = await GetOwnedPendingPaymentAsync(id);
        if (payment is null)
        {
            return NotFound();
        }

        await gateway.FailAsync(payment);

        if (payment.ReferenceType == PaymentReferenceType.Membership)
        {
            TempData["MembershipError"] = "Payment was cancelled. You can retry it any time from Memberships.";
            return RedirectToAction("Index", "Memberships");
        }

        TempData["BookingError"] = "Payment was cancelled. Your slot is still reserved — retry payment from My Bookings.";
        return RedirectToAction("Mine", "Bookings");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetryMembershipPayment(int membershipId)
    {
        var membership = await db.Memberships
            .Include(m => m.Plan)
            .FirstOrDefaultAsync(m => m.Id == membershipId && m.UserId == CurrentUserId && m.Status == MembershipStatus.Pending);
        if (membership is null)
        {
            return NotFound();
        }

        var payment = await gateway.InitiateAsync(CurrentUserId, PaymentReferenceType.Membership, membership.Id, membership.Plan!.BasePrice);
        return RedirectToAction(nameof(Pay), new { id = payment.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetryBookingPayment(int bookingId)
    {
        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == CurrentUserId && b.Status == BookingStatus.Confirmed);
        if (booking is null)
        {
            return NotFound();
        }

        var payment = await gateway.InitiateAsync(CurrentUserId, PaymentReferenceType.Booking, booking.Id, booking.Price);
        return RedirectToAction(nameof(Pay), new { id = payment.Id });
    }

    private async Task<Data.Entities.Payment?> GetOwnedPendingPaymentAsync(int id) =>
        await db.Payments.FirstOrDefaultAsync(p => p.Id == id && p.UserId == CurrentUserId && p.Status == PaymentStatus.Pending);

    private async Task<string> DescribeAsync(Data.Entities.Payment payment)
    {
        if (payment.ReferenceType == PaymentReferenceType.Membership)
        {
            var membership = await db.Memberships.Include(m => m.Plan).FirstOrDefaultAsync(m => m.Id == payment.ReferenceId);
            return membership?.Plan?.Name ?? "Membership";
        }

        var booking = await db.Bookings.Include(b => b.Listing).FirstOrDefaultAsync(b => b.Id == payment.ReferenceId);
        return booking?.Listing?.Name ?? "Booking";
    }
}
