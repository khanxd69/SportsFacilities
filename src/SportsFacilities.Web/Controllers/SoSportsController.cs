using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Models.Admin;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// S/O Sports admin area (§33, was "Head of Sports" before the 2026-08-13 naval rebrand —
// controller/route/view-folder renamed too, not just display text, per explicit request).
// This is the actual unblocking dependency for the rest of the admin hierarchy — Chiefs
// don't exist until S/O Sports creates them (§36), and Staff don't exist until a Chief
// creates them (§37) — so this had to come before a real Chief/Staff module could be
// anything more than a shell.
[Authorize(Policy = AuthPolicies.SoSports)]
[AppShell]
public class SoSportsController(
    ApplicationDbContext db,
    IPasswordHasher<AdminAccount> adminPasswordHasher,
    IEmailSender emailSender,
    IWebHostEnvironment environment,
    AuditService audit,
    AttendanceService attendanceService) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = $"{AdminRole.SoSports.DisplayName()} Dashboard";
        ViewData["AdminRole"] = AdminRole.SoSports;

        var monthStart = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        var today = DateOnly.FromDateTime(DateTime.Today);

        var totalMembers = await db.Users.CountAsync();
        var activeMemberships = await db.Memberships.CountAsync(m => m.Status == MembershipStatus.Active);
        var pendingApplications = await db.MembershipApplications.CountAsync(a => a.Status == MembershipApplicationStatus.Submitted);

        var bookingsThisMonth = await db.Bookings
            .CountAsync(b => b.Date >= monthStart && b.Status != BookingStatus.Cancelled);
        var monthStartUtc = DateTime.SpecifyKind(monthStart.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        // Revenue now comes from actually-completed Payments (Cash + Online) rather than
        // Booking/Membership prices directly — Payment rows exist for every path now that
        // self-service Online payments are real (Services/PaymentGatewayService.cs), so this
        // is the accurate "money actually collected" figure instead of the old approximation.
        var revenueThisMonth = await db.Payments
            .Where(p => p.Status == PaymentStatus.Completed && p.CreatedAt >= monthStartUtc)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        var staffPresentToday = await db.Attendances
            .CountAsync(a => a.Date == today && a.CheckInTime != null);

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

        return View(new SoSportsDashboardViewModel
        {
            TotalMembers = totalMembers,
            ActiveMemberships = activeMemberships,
            PendingApplications = pendingApplications,
            BookingsThisMonth = bookingsThisMonth,
            RevenueThisMonth = revenueThisMonth,
            StaffPresentToday = staffPresentToday,
            UpcomingBookings = upcomingBookings,
            FacilityUsage = facilityUsage.Select(f => (f.FacilityName, f.Count)).ToList(),
            CategoryDistribution = categoryDistribution.Select(c => (c.Category.DisplayName(), c.Count)).ToList()
        });
    }

    public async Task<IActionResult> Chiefs()
    {
        ViewData["AdminRole"] = AdminRole.SoSports;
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
        ViewData["AdminRole"] = AdminRole.SoSports;
        await PopulateAvailableFacilitiesAsync();
        return View(new CreateChiefViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateChief(CreateChiefViewModel model)
    {
        ViewData["AdminRole"] = AdminRole.SoSports;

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
        ViewData["AdminRole"] = AdminRole.SoSports;
        if (TempData["ChiefCreatedEmail"] is not string email)
        {
            return RedirectToAction(nameof(Chiefs));
        }
        ViewBag.Email = email;
        ViewBag.FacilityName = TempData["ChiefCreatedFacility"] as string;
        ViewBag.DevPassword = TempData["DevPassword"] as string;
        return View();
    }

    public async Task<IActionResult> Members(string? query, CustomerCategory? category, DateOnly? joinedFrom, DateOnly? joinedTo)
    {
        ViewData["Title"] = "Members";
        ViewData["AdminRole"] = AdminRole.SoSports;
        ViewBag.Query = query;
        ViewBag.Category = category;
        ViewBag.JoinedFrom = joinedFrom;
        ViewBag.JoinedTo = joinedTo;

        var users = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            users = users.Where(u => u.FullName.Contains(query) || u.Email.Contains(query));
        }
        if (category is not null)
        {
            users = users.Where(u => u.Category == category);
        }
        if (joinedFrom is not null)
        {
            var from = DateTime.SpecifyKind(joinedFrom.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            users = users.Where(u => u.CreatedAt >= from);
        }
        if (joinedTo is not null)
        {
            var to = DateTime.SpecifyKind(joinedTo.Value.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc);
            users = users.Where(u => u.CreatedAt <= to);
        }
        return View(await users.OrderBy(u => u.FullName).ToListAsync());
    }

    public async Task<IActionResult> Memberships()
    {
        ViewData["Title"] = "Memberships";
        ViewData["AdminRole"] = AdminRole.SoSports;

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
        ViewData["AdminRole"] = AdminRole.SoSports;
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
        ViewData["AdminRole"] = AdminRole.SoSports;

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
        ViewData["AdminRole"] = AdminRole.SoSports;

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

    // System-wide oversight, read-only — matches the pattern of every other page in this
    // controller (Members/Memberships/Bookings/Applications). Editing a listing's own
    // capacity/pricing/timings stays Chief-scoped (ChiefController.EditListing); this is not
    // a second edit surface, just visibility into every facility at once.
    public async Task<IActionResult> Facilities()
    {
        ViewData["Title"] = "Facilities & Listings";
        ViewData["AdminRole"] = AdminRole.SoSports;

        var facilities = await db.Facilities
            .Include(f => f.ChiefAccount)
            .Include(f => f.Listings)
            .OrderBy(f => f.Name)
            .ToListAsync();
        return View(facilities);
    }

    // The one write action on this otherwise read-only page (see the comment above
    // Facilities()) — deliberately narrow: just the on/off switch, not a second edit surface.
    // BookingsController/BookingService also check Facility.IsActive independently, so this
    // isn't the only thing standing between an inactive facility and a booking.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFacilityActive(int id)
    {
        var facility = await db.Facilities.FindAsync(id);
        if (facility is null)
        {
            return NotFound();
        }

        facility.IsActive = !facility.IsActive;
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "FacilityActiveToggled", "Facility", facility.Id, newState: $"IsActive={facility.IsActive}");

        TempData["ReviewSuccess"] = $"{facility.Name} is now {(facility.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Facilities));
    }

    // Revenue trend — same completed-Payment source as the dashboard's current-month figure,
    // just grouped by month instead of filtered to the current month only.
    public async Task<IActionResult> Reports()
    {
        ViewData["Title"] = "Reports";
        ViewData["AdminRole"] = AdminRole.SoSports;

        const int monthsBack = 6;
        var earliestMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(monthsBack - 1));
        var earliestUtc = DateTime.SpecifyKind(earliestMonth.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var completedPayments = await db.Payments
            .Where(p => p.Status == PaymentStatus.Completed && p.CreatedAt >= earliestUtc)
            .Select(p => new { p.CreatedAt, p.Amount, p.Method, p.ReferenceType })
            .ToListAsync();

        var trend = Enumerable.Range(0, monthsBack)
            .Select(offset => earliestMonth.AddMonths(offset))
            .Select(month =>
            {
                var monthPayments = completedPayments.Where(p => p.CreatedAt.Year == month.Year && p.CreatedAt.Month == month.Month).ToList();
                return new RevenueMonth
                {
                    Month = month,
                    CashRevenue = monthPayments.Where(p => p.Method == PaymentMethod.Cash).Sum(p => p.Amount),
                    OnlineRevenue = monthPayments.Where(p => p.Method == PaymentMethod.Online).Sum(p => p.Amount),
                    BookingRevenue = monthPayments.Where(p => p.ReferenceType == PaymentReferenceType.Booking).Sum(p => p.Amount),
                    MembershipRevenue = monthPayments.Where(p => p.ReferenceType == PaymentReferenceType.Membership).Sum(p => p.Amount)
                };
            })
            .ToList();

        return View(trend);
    }

    // Facility-tabbed, system-wide view of Staff self check-in/out (StaffController.CheckIn/
    // CheckOut) plus any Chief-marked Present/Absent rows (ChiefController.MarkAttendance) —
    // read-only here; editing is scoped to each facility's own Chief.
    public async Task<IActionResult> Attendance(int? facilityId, string? staffName, int? month, int? year)
    {
        ViewData["Title"] = "Attendance";
        ViewData["AdminRole"] = AdminRole.SoSports;

        var facilities = await db.Facilities.OrderBy(f => f.Name).ToListAsync();
        var selectedFacilityId = facilityId ?? facilities.FirstOrDefault()?.Id;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var selectedMonth = month is >= 1 and <= 12 ? month.Value : today.Month;
        var selectedYear = year is > 0 ? year.Value : today.Year;

        var staffQuery = db.AdminAccounts
            .Where(a => a.Role == AdminRole.Staff
                && db.Facilities.Any(f => f.Id == selectedFacilityId && f.ChiefAccountId == a.ChiefAdminId));
        if (!string.IsNullOrWhiteSpace(staffName))
        {
            staffQuery = staffQuery.Where(a => a.FullName.Contains(staffName));
        }
        var staff = await staffQuery.OrderBy(a => a.FullName).ToListAsync();

        var (todayRows, monthlyRows) = await attendanceService.BuildAsync(staff, selectedMonth, selectedYear);

        return View(new AttendanceViewModel
        {
            Facilities = facilities,
            SelectedFacilityId = selectedFacilityId,
            StaffName = staffName,
            Month = selectedMonth,
            Year = selectedYear,
            TodayRows = todayRows,
            MonthlyRows = monthlyRows
        });
    }

    public async Task<IActionResult> Staff()
    {
        ViewData["Title"] = "Staff";
        ViewData["AdminRole"] = AdminRole.SoSports;

        var staff = await db.AdminAccounts
            .Where(a => a.Role == AdminRole.Staff)
            .Include(a => a.ChiefAdmin)
            .OrderBy(a => a.FullName)
            .ToListAsync();
        return View(staff);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChief(int id)
    {
        var chief = await db.AdminAccounts.FirstOrDefaultAsync(a => a.Id == id && a.Role == AdminRole.Chief);
        if (chief is null)
        {
            return NotFound();
        }

        var currentAdminId = int.Parse(User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!);
        if (chief.Id == currentAdminId)
        {
            TempData["ReviewError"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Chiefs));
        }

        // Unassign facility before deletion to avoid FK constraint issues
        var facilities = await db.Facilities.Where(f => f.ChiefAccountId == chief.Id).ToListAsync();
        foreach (var facility in facilities)
        {
            facility.ChiefAccountId = null;
        }

        // Unlink any staff reporting to this chief
        var staff = await db.AdminAccounts.Where(a => a.ChiefAdminId == chief.Id).ToListAsync();
        foreach (var s in staff)
        {
            s.ChiefAdminId = null;
        }

        db.AdminAccounts.Remove(chief);
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "ChiefDeleted", "AdminAccount", chief.Id, previousState: chief.Email);

        TempData["ReviewSuccess"] = $"{chief.FullName} has been removed.";
        return RedirectToAction(nameof(Chiefs));
    }

    private async Task PopulateAvailableFacilitiesAsync()
    {
        ViewBag.AvailableFacilities = await db.Facilities
            .Where(f => f.ChiefAccountId == null)
            .ToListAsync();
    }
}
