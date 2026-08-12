using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Phase 7 (Dev-Docs architecture-checkpoint.md §1): date/slot selection, availability,
// price resolution, booking confirmation, cancellation. No real payment gateway yet — a
// booking confirms immediately on creation (Payments module is Phase 10). Golf is excluded
// throughout — the prototype does not implement Golf booking (§40/§41).
[Authorize(Policy = AuthPolicies.Customer)]
public class BookingsController(ApplicationDbContext db, BookingService bookingService, AuditService audit) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Create(int listingId, DateOnly? date)
    {
        var listing = await db.Listings
            .Include(l => l.Facility)
            .FirstOrDefaultAsync(l => l.Id == listingId && l.IsActive);

        if (listing?.Facility is null || listing.Facility.CoveredByMembership != MembershipType.Gymnasium)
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
        var result = await bookingService.CreateBookingAsync(CurrentUserId, listingId, date, start, end);
        if (!result.Success)
        {
            TempData["BookingError"] = result.Error;
            return RedirectToAction(nameof(Create), new { listingId, date });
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
