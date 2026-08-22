using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Staff dashboard + offline/cash booking (§19/§20/§38). A Staff member only ever sees/acts
// on listings a Chief has assigned them (§21) — enforced server-side on every action here,
// not just by hiding the picker. "Search active members" (§23) is a simple email/name
// lookup; there's no separate member-card-scan flow in this prototype (flagged in Phase 8's
// notes as a [REC] assumption already).
[Authorize(Policy = AuthPolicies.Staff)]
[AppShell]
public class StaffController(ApplicationDbContext db, BookingService bookingService, AuditService audit) : Controller
{
    private int CurrentStaffId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Staff Dashboard";
        ViewData["AdminRole"] = AdminRole.Staff;

        var assignedListings = await GetAssignedListingsAsync();
        var listingIds = assignedListings.Select(l => l.Id).ToList();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var todaysBookings = await db.Bookings
            .Include(b => b.Listing)
            .Include(b => b.User)
            .Where(b => listingIds.Contains(b.ListingId) && b.Date == today && b.Status != BookingStatus.Cancelled)
            .OrderBy(b => b.StartTime)
            .ToListAsync();

        ViewBag.AssignedListings = assignedListings;
        ViewBag.TodayAttendance = await db.Attendances
            .FirstOrDefaultAsync(a => a.StaffAccountId == CurrentStaffId && a.Date == today);
        return View(todaysBookings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var record = await db.Attendances.FirstOrDefaultAsync(a => a.StaffAccountId == CurrentStaffId && a.Date == today);
        if (record is null)
        {
            record = new Data.Entities.Attendance { StaffAccountId = CurrentStaffId, Date = today };
            db.Attendances.Add(record);
        }
        if (record.CheckInTime is null)
        {
            record.CheckInTime = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var record = await db.Attendances.FirstOrDefaultAsync(a => a.StaffAccountId == CurrentStaffId && a.Date == today);
        if (record?.CheckInTime is not null && record.CheckOutTime is null)
        {
            record.CheckOutTime = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> SearchMembers(string? query)
    {
        ViewData["AdminRole"] = AdminRole.Staff;
        ViewBag.Query = query;

        var results = string.IsNullOrWhiteSpace(query)
            ? []
            : await db.Users
                .Where(u => u.Email.Contains(query) || u.FullName.Contains(query))
                .Take(20)
                .ToListAsync();
        return View(results);
    }

    [HttpGet]
    public async Task<IActionResult> CreateOfflineBooking(int userId, int? listingId, DateOnly? date)
    {
        ViewData["AdminRole"] = AdminRole.Staff;

        var customer = await db.Users.FindAsync(userId);
        if (customer is null)
        {
            return NotFound();
        }

        var assignedListings = await GetAssignedListingsAsync();
        ViewBag.Customer = customer;
        ViewBag.AssignedListings = assignedListings;

        if (listingId is null)
        {
            return View();
        }

        var listing = assignedListings.FirstOrDefault(l => l.Id == listingId);
        if (listing is null)
        {
            return NotFound();
        }

        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var slots = await bookingService.GetSlotOptionsAsync(listingId.Value, selectedDate, customer.Category);

        ViewBag.Listing = listing;
        ViewBag.SelectedDate = selectedDate;
        ViewBag.MinDate = DateOnly.FromDateTime(DateTime.Today);
        ViewBag.MaxDate = DateOnly.FromDateTime(DateTime.Today.AddDays(BookingSlots.MaxDaysAhead));
        return View("CreateOfflineBookingSlots", slots);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookOffline(int userId, int listingId, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var assignedListings = await GetAssignedListingsAsync();
        if (assignedListings.All(l => l.Id != listingId))
        {
            return Forbid();
        }

        var result = await bookingService.CreateBookingAsync(
            userId, listingId, date, start, end,
            createdByAdminId: CurrentStaffId, recordCashPayment: true);

        if (!result.Success)
        {
            TempData["BookingError"] = result.Error;
            return RedirectToAction(nameof(CreateOfflineBooking), new { userId, listingId, date });
        }

        await audit.LogAsync(User, "OfflineBookingCreated", "Booking", result.Booking!.Id,
            newState: $"Cash payment PKR {result.Booking.Price:0.##}");

        TempData["OfflineBookingSuccess"] = true;
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<Data.Entities.Listing>> GetAssignedListingsAsync()
    {
        return await db.StaffListingPermissions
            .Where(p => p.StaffAdminId == CurrentStaffId && p.IsActive)
            .Include(p => p.Listing)
            .Select(p => p.Listing!)
            .OrderBy(l => l.Name)
            .ToListAsync();
    }

    public async Task<IActionResult> ActiveMembers()
    {
        ViewData["Title"] = "Active Members";
        ViewData["AdminRole"] = AdminRole.Staff;

        var activeMembers = await db.Memberships
            .Include(m => m.User)
            .Include(m => m.Plan)
            .Where(m => m.Status == MembershipStatus.Active || m.Status == MembershipStatus.Pending)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        return View(activeMembers);
    }
}
