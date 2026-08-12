using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Models.Admin;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Head of Sports admin area (§33). This is the actual unblocking dependency for the rest of
// the admin hierarchy — Chiefs don't exist until Head of Sports creates them (§36), and
// Staff don't exist until a Chief creates them (§37) — so this had to come before a real
// Chief/Staff module could be anything more than a shell.
[Authorize(Policy = AuthPolicies.HeadOfSports)]
public class HeadOfSportsController(
    ApplicationDbContext db,
    IPasswordHasher<AdminAccount> adminPasswordHasher,
    IEmailSender emailSender,
    IWebHostEnvironment environment,
    AuditService audit) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Head of Sports Dashboard";
        ViewData["AdminRole"] = AdminRole.HeadOfSports;

        var monthStart = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        var today = DateOnly.FromDateTime(DateTime.Today);

        var totalMembers = await db.Users.CountAsync();
        var activeMemberships = await db.Memberships.CountAsync(m => m.Status == MembershipStatus.Active);
        var pendingApplications = await db.MembershipApplications.CountAsync(a => a.Status == MembershipApplicationStatus.Submitted);

        var bookingsThisMonth = await db.Bookings
            .CountAsync(b => b.Date >= monthStart && b.Status != BookingStatus.Cancelled);
        var bookingRevenueThisMonth = await db.Bookings
            .Where(b => b.Date >= monthStart && b.Status != BookingStatus.Cancelled)
            .SumAsync(b => (decimal?)b.Price) ?? 0m;
        var monthStartUtc = DateTime.SpecifyKind(monthStart.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var membershipRevenueThisMonth = await db.Memberships
            .Include(m => m.Plan)
            .Where(m => m.CreatedAt >= monthStartUtc)
            .SumAsync(m => (decimal?)m.Plan!.BasePrice) ?? 0m;

        var upcomingBookings = await db.Bookings
            .Include(b => b.Listing)
            .Include(b => b.User)
            .Where(b => b.Date >= today && b.Status == BookingStatus.Confirmed)
            .OrderBy(b => b.Date).ThenBy(b => b.StartTime)
            .Take(10)
            .ToListAsync();

        var facilityUsage = await db.Bookings
            .Include(b => b.Listing).ThenInclude(l => l!.Facility)
            .Where(b => b.Status != BookingStatus.Cancelled)
            .GroupBy(b => b.Listing!.Facility!.Name)
            .Select(g => new { FacilityName = g.Key, Count = g.Count() })
            .ToListAsync();

        var categoryDistribution = await db.Users
            .GroupBy(u => u.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .ToListAsync();

        return View(new HeadOfSportsDashboardViewModel
        {
            TotalMembers = totalMembers,
            ActiveMemberships = activeMemberships,
            PendingApplications = pendingApplications,
            BookingsThisMonth = bookingsThisMonth,
            RevenueThisMonth = bookingRevenueThisMonth + membershipRevenueThisMonth,
            UpcomingBookings = upcomingBookings,
            FacilityUsage = facilityUsage.Select(f => (f.FacilityName, f.Count)).ToList(),
            CategoryDistribution = categoryDistribution.Select(c => (c.Category.ToString(), c.Count)).ToList()
        });
    }

    public async Task<IActionResult> Chiefs()
    {
        ViewData["AdminRole"] = AdminRole.HeadOfSports;
        var chiefs = await db.AdminAccounts
            .Where(a => a.Role == AdminRole.Chief)
            .ToListAsync();
        var facilities = await db.Facilities.ToListAsync();
        ViewBag.Facilities = facilities;
        return View(chiefs);
    }

    [HttpGet]
    public async Task<IActionResult> CreateChief()
    {
        ViewData["AdminRole"] = AdminRole.HeadOfSports;
        await PopulateAvailableFacilitiesAsync();
        return View(new CreateChiefViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateChief(CreateChiefViewModel model)
    {
        ViewData["AdminRole"] = AdminRole.HeadOfSports;

        if (await db.AdminAccounts.AnyAsync(a => a.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "An admin account with this email already exists.");
        }

        var facility = await db.Facilities.FindAsync(model.FacilityId);
        if (facility is null || facility.ChiefAccountId is not null)
        {
            ModelState.AddModelError(nameof(model.FacilityId), "Select a facility that doesn't already have a Chief.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateAvailableFacilitiesAsync();
            return View(model);
        }

        var password = CredentialGenerator.GeneratePassword();
        var chief = new AdminAccount
        {
            FullName = model.FullName,
            Email = model.Email,
            Role = AdminRole.Chief,
            PasswordHash = string.Empty,
            MustChangePassword = true
        };
        chief.PasswordHash = adminPasswordHasher.HashPassword(chief, password);

        db.AdminAccounts.Add(chief);
        await db.SaveChangesAsync();

        facility!.ChiefAccountId = chief.Id;
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "ChiefCreated", "AdminAccount", chief.Id, newState: $"Chief of {facility.Name}");

        await emailSender.SendAsync(chief.Email, "Your Sports Facilities Chief account",
            $"Hello {chief.FullName},\n\nYou've been made Chief of {facility.Name}.\nEmail: {chief.Email}\nTemporary password: {password}\n\nYou'll be asked to set a new password on first login.");

        TempData["ChiefCreatedEmail"] = chief.Email;
        TempData["ChiefCreatedFacility"] = facility.Name;
        if (environment.IsDevelopment())
        {
            TempData["DevPassword"] = password;
        }
        return RedirectToAction(nameof(ChiefCreated));
    }

    [HttpGet]
    public IActionResult ChiefCreated()
    {
        ViewData["AdminRole"] = AdminRole.HeadOfSports;
        if (TempData["ChiefCreatedEmail"] is not string email)
        {
            return RedirectToAction(nameof(Chiefs));
        }
        ViewBag.Email = email;
        ViewBag.FacilityName = TempData["ChiefCreatedFacility"] as string;
        ViewBag.DevPassword = TempData["DevPassword"] as string;
        return View();
    }

    public async Task<IActionResult> Members(string? query)
    {
        ViewData["Title"] = "Members";
        ViewData["AdminRole"] = AdminRole.HeadOfSports;
        ViewBag.Query = query;

        var users = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            users = users.Where(u => u.FullName.Contains(query) || u.Email.Contains(query));
        }
        return View(await users.OrderBy(u => u.FullName).ToListAsync());
    }

    public async Task<IActionResult> Memberships()
    {
        ViewData["Title"] = "Memberships";
        ViewData["AdminRole"] = AdminRole.HeadOfSports;

        var memberships = await db.Memberships
            .Include(m => m.User)
            .Include(m => m.Plan)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();
        return View(memberships);
    }

    public async Task<IActionResult> Bookings(string? status)
    {
        ViewData["Title"] = "Bookings";
        ViewData["AdminRole"] = AdminRole.HeadOfSports;
        ViewBag.SelectedStatus = status;

        var bookings = db.Bookings
            .Include(b => b.Listing)
            .Include(b => b.User)
            .AsQueryable();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var parsedStatus))
        {
            bookings = bookings.Where(b => b.Status == parsedStatus);
        }

        return View(await bookings.OrderByDescending(b => b.Date).ThenByDescending(b => b.StartTime).Take(200).ToListAsync());
    }

    public async Task<IActionResult> Applications()
    {
        ViewData["Title"] = "Membership Applications";
        ViewData["AdminRole"] = AdminRole.HeadOfSports;

        var applications = await db.MembershipApplications
            .Include(a => a.User)
            .Include(a => a.Plan)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();
        return View(applications);
    }

    public async Task<IActionResult> AuditLogs(string? entityType)
    {
        ViewData["Title"] = "Audit Logs";
        ViewData["AdminRole"] = AdminRole.HeadOfSports;

        var query = db.AuditLogs.AsQueryable();
        if (!string.IsNullOrEmpty(entityType))
        {
            query = query.Where(a => a.EntityType == entityType);
        }

        var logs = await query.OrderByDescending(a => a.Timestamp).Take(200).ToListAsync();
        var entityTypes = await db.AuditLogs.Select(a => a.EntityType).Distinct().OrderBy(t => t).ToListAsync();

        ViewBag.EntityTypes = entityTypes;
        ViewBag.SelectedEntityType = entityType;
        return View(logs);
    }

    private async Task PopulateAvailableFacilitiesAsync()
    {
        ViewBag.AvailableFacilities = await db.Facilities
            .Where(f => f.ChiefAccountId == null)
            .ToListAsync();
    }
}
