using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Phase 7 (Dev-Docs architecture-checkpoint.md §1): date/slot selection, availability,
// price resolution, booking confirmation, cancellation. A booking confirms (slot reserved)
// immediately on creation; payment is a separate Pending step handed off to PaymentsController
// right after (SIMULATED GATEWAY — see Services/PaymentGatewayService.cs). Golf is excluded
// throughout — the prototype does not implement Golf booking (§40/§41).
[Authorize(Policy = AuthPolicies.Customer)]
[AppShell]
public class BookingsController(ApplicationDbContext db, BookingService bookingService, AuditService audit) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Create(int listingId, DateOnly? date)
    {
        // IsSupersededAlias keeps the duplicate "Padel" row out of the booking flow: the listing
        // is no longer offered on any customer-facing page, so a pasted ?listingId= for it must
        // 404 as well. The check runs in memory on the single loaded row rather than inside the
        // LINQ predicate, because the alias table is a plain in-memory list. This only narrows
        // which listings are bookable; slot availability, pricing, capacity, user filtering and
        // the booking/payment flow itself are untouched.
        var listing = await db.Listings
            .Include(l => l.Facility)
            .FirstOrDefaultAsync(l => l.Id == listingId && l.IsActive);

        if (listing is null || Facility.IsSupersededAlias(listing.Name)
            || listing.Facility is null
            || listing.Facility.CoveredByMembership != MembershipType.Gymnasium
            || !listing.Facility.IsActive)
        {
            return NotFound();
        }

        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var user = await db.Users.FindAsync(CurrentUserId);
        var slots = await bookingService.GetSlotOptionsAsync(listingId, selectedDate, user!.Category);

        ViewBag.Listing = listing;
        ViewBag.SelectedDate = selectedDate;
        ViewBag.MinDate = DateOnly.FromDateTime(DateTime.Today);
        ViewBag.MaxDate = DateOnly.FromDateTime(DateTime.Today.AddDays(BookingSlots.MaxDaysAhead));
        return View(slots);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int listingId, DateOnly date, TimeOnly start, TimeOnly end)
    {
        // Same guard as Create, so a hand-crafted post cannot create a booking against the
        // duplicate "Padel" row that no customer-facing page offers. The request otherwise
        // reaches BookingService unchanged.
        var listing = await db.Listings.FirstOrDefaultAsync(l => l.Id == listingId && l.IsActive);
        if (listing is null || Facility.IsSupersededAlias(listing.Name))
        {
            return NotFound();
        }

        var result = await bookingService.CreateBookingAsync(CurrentUserId, listingId, date, start, end);
        if (!result.Success)
        {
            TempData["BookingError"] = result.Error;
            return RedirectToAction(nameof(Create), new { listingId, date });
        }

        // Booking is confirmed immediately (slot reserved); payment is a separate Pending
        // step completed via PaymentsController (SIMULATED GATEWAY — see PaymentGatewayService).
        if (result.Payment is not null)
        {
            return RedirectToAction("Pay", "Payments", new { id = result.Payment.Id });
        }
        return RedirectToAction(nameof(Confirmation), new { id = result.Booking!.Id });
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var booking = await db.Bookings
            .Include(b => b.Listing)
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == CurrentUserId);
        if (booking is null)
        {
            return NotFound();
        }
        return View(booking);
    }

    public async Task<IActionResult> Mine()
    {
        var bookings = await db.Bookings
            .Include(b => b.Listing)
            .Where(b => b.UserId == CurrentUserId)
            .OrderByDescending(b => b.Date)
            .ThenByDescending(b => b.StartTime)
            .ToListAsync();

        var bookingIds = bookings.Select(b => b.Id).ToList();
        var payments = await db.Payments
            .Where(p => p.ReferenceType == PaymentReferenceType.Booking && bookingIds.Contains(p.ReferenceId))
            .ToListAsync();
        ViewBag.LatestPaymentByBookingId = payments
            .GroupBy(p => p.ReferenceId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.CreatedAt).First());

        return View(bookings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await bookingService.CancelBookingAsync(id, CurrentUserId);
        if (result.Success)
        {
            await audit.LogAsync(User, "BookingCancelled", "Booking", id, previousState: "Confirmed", newState: "Cancelled");
        }
        TempData[result.Success ? "BookingCancelled" : "BookingError"] = result.Success ? true : result.Error;
        return RedirectToAction(nameof(Mine));
    }
}
