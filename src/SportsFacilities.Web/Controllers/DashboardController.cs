using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Models.Dashboard;

namespace SportsFacilities.Web.Controllers;

// Customer dashboard shell (Phase 5, Dev-Docs architecture-checkpoint.md §1). "My Bookings"
// and "My Membership" now show real data since Phase 7 (Booking) and Phase 8 (Membership
// application) are built.
[Authorize(Policy = AuthPolicies.Customer)]
[AppShell]
public class DashboardController(ApplicationDbContext db, IPasswordHasher<User> userPasswordHasher) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        if (user is null)
        {
            return NotFound();
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var upcomingBookings = await db.Bookings
            .Include(b => b.Listing)
            .Where(b => b.UserId == CurrentUserId
                && b.Status == BookingStatus.Confirmed
                && b.Date >= today)
            .OrderBy(b => b.Date)
            .ThenBy(b => b.StartTime)
            .Take(5)
            .ToListAsync();

        var latestApplication = await db.MembershipApplications
            .Include(a => a.Plan)
            .Where(a => a.UserId == CurrentUserId)
            .OrderByDescending(a => a.SubmittedAt)
            .FirstOrDefaultAsync();

        return View(new DashboardIndexViewModel
        {
            User = user,
            UpcomingBookings = upcomingBookings,
            LatestMembershipApplication = latestApplication
        });
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        if (user is null)
        {
            return NotFound();
        }

        return View(new ProfileViewModel
        {
            Email = user.Email,
            Category = user.Category,
            PNumber = user.PNumber,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Designation = user.Designation
        });
    }

    public async Task<IActionResult> Facilities()
    {
        var facilities = await db.Facilities
            .Where(f => f.IsActive)
            .Include(f => f.Listings)
            .OrderBy(f => f.Name)
            .ToListAsync();
        return View(facilities);
    }

    [HttpGet]
    public async Task<IActionResult> FacilityDetails(int id)
    {
        var facility = await db.Facilities
            .Include(f => f.Listings)
            .FirstOrDefaultAsync(f => f.Id == id && f.IsActive);

        if (facility is null)
        {
            return NotFound();
        }

        var listingIds = facility.Listings.Select(l => l.Id).ToList();
        var timeSlots = await db.ListingTimeSlots
            .Where(t => listingIds.Contains(t.ListingId) && t.IsActive)
            .OrderBy(t => t.StartTime)
            .ToListAsync();
        ViewBag.TimeSlotsByListingId = timeSlots
            .GroupBy(t => t.ListingId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return View(facility);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        if (user is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Email = user.Email;
            model.Category = user.Category;
            model.PNumber = user.PNumber;
            return View(model);
        }

        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        if (user.Category is CustomerCategory.CpoSailor or CustomerCategory.Officer)
        {
            user.Designation = model.Designation;
        }

        await db.SaveChangesAsync();

        TempData["ProfileUpdated"] = true;
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new SportsFacilities.Web.Models.Account.ChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(SportsFacilities.Web.Models.Account.ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await db.Users.FindAsync(CurrentUserId);
        if (user is null)
        {
            return NotFound();
        }

        if (userPasswordHasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
            return View(model);
        }

        user.PasswordHash = userPasswordHasher.HashPassword(user, model.NewPassword);
        await db.SaveChangesAsync();

        TempData["PasswordChanged"] = true;
        return RedirectToAction(nameof(Index));
    }
}
