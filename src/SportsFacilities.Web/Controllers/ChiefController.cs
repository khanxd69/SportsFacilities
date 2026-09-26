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

// Real Chief membership-application review (§24/§26), Staff management (§37), and listing
// pricing/capacity edit (§37). A Chief reviews applications whose plan's MembershipType
// matches any facility they're responsible for — Gymnasium Membership covers 2 facilities
// (§5), so if those facilities have different Chiefs, both currently see the same
// Gymnasium-type applications ([REC] interpretation — the spec doesn't assign a single owner
// for a membership type that spans facilities).
[Authorize(Policy = AuthPolicies.Chief)]
[AppShell]
public class ChiefController(
    ApplicationDbContext db,
    IPasswordHasher<AdminAccount> adminPasswordHasher,
    IEmailSender emailSender,
    IWebHostEnvironment environment,
    AuditService audit,
    PaymentGatewayService gateway,
    AttendanceService attendanceService) : Controller
{
    private int CurrentChiefId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Chief Dashboard";
        ViewData["AdminRole"] = AdminRole.Chief;

        var facilities = await db.Facilities.Where(f => f.ChiefAccountId == CurrentChiefId).ToListAsync();
        var membershipTypes = facilities.Select(f => f.CoveredByMembership).Distinct().ToList();
        var pendingCount = await db.MembershipApplications
            .Include(a => a.Plan)
            .CountAsync(a => a.Status == MembershipApplicationStatus.Submitted
                && membershipTypes.Contains(a.Plan!.Type));

        ViewBag.Facilities = facilities;
        ViewBag.PendingCount = pendingCount;
        return View();
    }

    public async Task<IActionResult> Applications()
    {
        ViewData["Title"] = "Membership Applications";
        ViewData["AdminRole"] = AdminRole.Chief;

        var membershipTypes = await db.Facilities
            .Where(f => f.ChiefAccountId == CurrentChiefId)
            .Select(f => f.CoveredByMembership)
            .Distinct()
            .ToListAsync();

        var applications = await db.MembershipApplications
            .Include(a => a.Plan)
            .Include(a => a.User)
            .Include(a => a.Documents)
            .Where(a => membershipTypes.Contains(a.Plan!.Type))
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        return View(applications);
    }

    public async Task<IActionResult> Review(int id)
    {
        ViewData["AdminRole"] = AdminRole.Chief;

        var application = await GetReviewableApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }
        ViewData["Title"] = $"Review — {application.User?.FullName}";
        return View(application);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyDocument(int documentId, int applicationId)
    {
        var application = await GetReviewableApplicationAsync(applicationId);
        if (application is null)
        {
            return NotFound();
        }

        var document = application.Documents.FirstOrDefault(d => d.Id == documentId);
        if (document is not null)
        {
            document.VerificationStatus = DocumentVerificationStatus.Verified;
            document.VerifiedByAdminId = CurrentChiefId;
            document.VerifiedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await audit.LogAsync(User, "DocumentVerified", "Document", document.Id,
                previousState: "Submitted", newState: "Verified");
        }

        return RedirectToAction(nameof(Review), new { id = applicationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var application = await GetReviewableApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }

        if (application.Documents.Any(d => d.VerificationStatus != DocumentVerificationStatus.Verified))
        {
            TempData["ReviewError"] = "All documents must be verified before approving (§26/§28).";
            return RedirectToAction(nameof(Review), new { id });
        }

        // The review page only offers Approve while the application is Submitted, but a replayed
        // POST (double submit, stale tab) would otherwise create a second Membership for the
        // same member and plan. Status is re-checked here so the backend, not just the view,
        // guarantees one membership per approved application.
        if (application.Status != MembershipApplicationStatus.Submitted)
        {
            TempData["ReviewError"] = "This application has already been reviewed.";
            return RedirectToAction(nameof(Review), new { id });
        }

        application.Status = MembershipApplicationStatus.Approved;
        application.ReviewedByAdminId = CurrentChiefId;
        application.ReviewedAt = DateTime.UtcNow;

        // §28: Documents + Approval + Payment -> Active. Approval creates the Membership as
        // Pending and starts an Online Payment (SIMULATED GATEWAY — see
        // Services/PaymentGatewayService.cs) rather than activating immediately; the customer
        // completes payment from their Memberships page, which is what actually sets
        // Status=Active and stamps Start/ExpiryDate (PaymentsController.Complete).
        var membership = new Membership
        {
            UserId = application.UserId,
            PlanId = application.PlanId,
            MemberIdCode = MemberIdGenerator.NextMembershipCode(db),
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            Status = MembershipStatus.Pending,
            IsFamilyEnabled = application.User!.Category is CustomerCategory.CpoSailor or CustomerCategory.Officer
        };
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        await gateway.InitiateAsync(application.UserId, PaymentReferenceType.Membership, membership.Id, application.Plan!.BasePrice);

        await audit.LogAsync(User, "ApplicationApproved", "MembershipApplication", application.Id,
            previousState: "Submitted", newState: "Approved");
        TempData["ReviewSuccess"] = "Application approved. Membership will activate once the member completes payment.";
        return RedirectToAction(nameof(Applications));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason)
    {
        var application = await GetReviewableApplicationAsync(id);
        if (application is null)
        {
            return NotFound();
        }

        application.Status = MembershipApplicationStatus.Rejected;
        application.ReviewNote = string.IsNullOrWhiteSpace(reason) ? "Rejected by Chief." : reason;
        application.ReviewedByAdminId = CurrentChiefId;
        application.ReviewedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "ApplicationRejected", "MembershipApplication", application.Id,
            previousState: "Submitted", newState: $"Rejected: {application.ReviewNote}");

        TempData["ReviewSuccess"] = "Application rejected.";
        return RedirectToAction(nameof(Applications));
    }

    public async Task<IActionResult> Staff()
    {
        ViewData["Title"] = "Staff";
        ViewData["AdminRole"] = AdminRole.Chief;

        var staff = await db.AdminAccounts
            .Where(a => a.Role == AdminRole.Staff && a.ChiefAdminId == CurrentChiefId)
            .ToListAsync();
        var permissionCounts = await db.StaffListingPermissions
            .Where(p => p.IsActive && staff.Select(s => s.Id).Contains(p.StaffAdminId))
            .GroupBy(p => p.StaffAdminId)
            .Select(g => new { StaffAdminId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.StaffAdminId, g => g.Count);

        ViewBag.PermissionCounts = permissionCounts;
        return View(staff);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStaff(int id)
    {
        var staff = await db.AdminAccounts
            .FirstOrDefaultAsync(a => a.Id == id && a.Role == AdminRole.Staff && a.ChiefAdminId == CurrentChiefId);
        if (staff is null)
        {
            return NotFound();
        }

        // Remove listing permissions first
        var permissions = await db.StaffListingPermissions
            .Where(p => p.StaffAdminId == staff.Id)
            .ToListAsync();
        db.StaffListingPermissions.RemoveRange(permissions);

        db.AdminAccounts.Remove(staff);
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "StaffDeleted", "AdminAccount", staff.Id, previousState: staff.Email);

        TempData["ReviewSuccess"] = $"{staff.FullName} has been removed.";
        return RedirectToAction(nameof(Staff));
    }

    [HttpGet]
    public IActionResult CreateStaff()
    {
        ViewData["AdminRole"] = AdminRole.Chief;
        return View(new CreateStaffViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStaff(CreateStaffViewModel model)
    {
        ViewData["AdminRole"] = AdminRole.Chief;

        if (await db.AdminAccounts.AnyAsync(a => a.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "An admin account with this email already exists.");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var password = CredentialGenerator.GeneratePassword();
        var staff = new AdminAccount
        {
            FullName = model.FullName,
            Email = model.Email,
            Role = AdminRole.Staff,
            ChiefAdminId = CurrentChiefId,
            PasswordHash = string.Empty,
            MustChangePassword = true
        };
        staff.PasswordHash = adminPasswordHasher.HashPassword(staff, password);

        db.AdminAccounts.Add(staff);
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "StaffCreated", "AdminAccount", staff.Id);

        await emailSender.SendAsync(staff.Email, "Your Sports Facilities Staff account",
            $"Hello {staff.FullName},\n\nYou've been added as Staff.\nEmail: {staff.Email}\nTemporary password: {password}\n\nYou'll be asked to set a new password on first login.");

        TempData["StaffCreatedEmail"] = staff.Email;
        TempData["DevPassword"] = password;
        return RedirectToAction(nameof(StaffCreated), new { id = staff.Id });
    }

    [HttpGet]
    public IActionResult StaffCreated(int id)
    {
        ViewData["AdminRole"] = AdminRole.Chief;
        if (TempData["StaffCreatedEmail"] is not string email)
        {
            return RedirectToAction(nameof(Staff));
        }
        ViewBag.Email = email;
        ViewBag.StaffId = id;
        ViewBag.DevPassword = TempData["DevPassword"] as string;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> AssignListings(int id)
    {
        ViewData["AdminRole"] = AdminRole.Chief;

        var staff = await db.AdminAccounts
            .FirstOrDefaultAsync(a => a.Id == id && a.Role == AdminRole.Staff && a.ChiefAdminId == CurrentChiefId);
        if (staff is null)
        {
            return NotFound();
        }

        var facilityListings = await db.Listings
            .Where(l => db.Facilities.Any(f => f.Id == l.FacilityId && f.ChiefAccountId == CurrentChiefId))
            .OrderBy(l => l.Name)
            .ToListAsync();
        var assignedListingIds = await db.StaffListingPermissions
            .Where(p => p.StaffAdminId == id && p.IsActive)
            .Select(p => p.ListingId)
            .ToListAsync();

        ViewBag.Staff = staff;
        ViewBag.AssignedListingIds = assignedListingIds.ToHashSet();
        return View(facilityListings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignListings(int id, List<int> listingIds)
    {
        var staff = await db.AdminAccounts
            .FirstOrDefaultAsync(a => a.Id == id && a.Role == AdminRole.Staff && a.ChiefAdminId == CurrentChiefId);
        if (staff is null)
        {
            return NotFound();
        }

        var facilityListingIds = await db.Listings
            .Where(l => db.Facilities.Any(f => f.Id == l.FacilityId && f.ChiefAccountId == CurrentChiefId))
            .Select(l => l.Id)
            .ToListAsync();
        // Only listings this Chief actually manages can be granted — a posted list can't
        // smuggle in a listing from someone else's facility.
        var validSelectedIds = listingIds.Where(facilityListingIds.Contains).ToHashSet();

        var existingPermissions = await db.StaffListingPermissions
            .Where(p => p.StaffAdminId == id)
            .ToListAsync();

        foreach (var permission in existingPermissions)
        {
            permission.IsActive = validSelectedIds.Contains(permission.ListingId);
        }
        foreach (var listingId in validSelectedIds.Where(lid => existingPermissions.All(p => p.ListingId != lid)))
        {
            db.StaffListingPermissions.Add(new StaffListingPermission { StaffAdminId = id, ListingId = listingId });
        }

        await db.SaveChangesAsync();
        await audit.LogAsync(User, "StaffListingsAssigned", "AdminAccount", id,
            newState: $"{validSelectedIds.Count} listing(s)");
        TempData["ReviewSuccess"] = "Listing assignments updated.";
        return RedirectToAction(nameof(Staff));
    }

    // Facility-scoped Attendance — a Chief's own staff (via AdminAccount.ChiefAdminId, same
    // scoping as Staff()/AssignListings()), with the ability to mark Present/Absent for any
    // date directly (MarkAttendance below), not just read back self-check-in timestamps.
    public async Task<IActionResult> Attendance(string? staffName, int? month, int? year)
    {
        ViewData["Title"] = "Attendance";
        ViewData["AdminRole"] = AdminRole.Chief;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var selectedMonth = month is >= 1 and <= 12 ? month.Value : today.Month;
        var selectedYear = year is > 0 ? year.Value : today.Year;

        var staffQuery = db.AdminAccounts.Where(a => a.Role == AdminRole.Staff && a.ChiefAdminId == CurrentChiefId);
        if (!string.IsNullOrWhiteSpace(staffName))
        {
            staffQuery = staffQuery.Where(a => a.FullName.Contains(staffName));
        }
        var staff = await staffQuery.OrderBy(a => a.FullName).ToListAsync();

        var (todayRows, monthlyRows) = await attendanceService.BuildAsync(staff, selectedMonth, selectedYear);

        return View(new AttendanceViewModel
        {
            Facilities = await db.Facilities.Where(f => f.ChiefAccountId == CurrentChiefId).ToListAsync(),
            StaffName = staffName,
            Month = selectedMonth,
            Year = selectedYear,
            TodayRows = todayRows,
            MonthlyRows = monthlyRows
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAttendance(int staffAccountId, DateOnly date, AttendanceStatus status)
    {
        // Never trust the posted staffAccountId alone — only a staff member actually
        // belonging to this Chief can have their attendance touched.
        var staff = await db.AdminAccounts
            .FirstOrDefaultAsync(a => a.Id == staffAccountId && a.Role == AdminRole.Staff && a.ChiefAdminId == CurrentChiefId);
        if (staff is null)
        {
            return NotFound();
        }

        var record = await db.Attendances.FirstOrDefaultAsync(a => a.StaffAccountId == staffAccountId && a.Date == date);
        if (record is null)
        {
            record = new Attendance { StaffAccountId = staffAccountId, Date = date };
            db.Attendances.Add(record);
        }
        var previousStatus = record.Status;
        record.Status = status;
        await db.SaveChangesAsync();

        await audit.LogAsync(User, "AttendanceMarked", "Attendance", record.Id,
            previousState: previousStatus.ToString(), newState: $"{status} on {date:MMM d, yyyy} for {staff.FullName}");

        TempData["ReviewSuccess"] = $"{staff.FullName} marked {status} for {date:MMM d, yyyy}.";
        return RedirectToAction(nameof(Attendance));
    }

    // Facility-scoped Bookings oversight — same read-only, status-filtered shape as
    // SoSportsController.Bookings, just restricted to listings under this Chief's own
    // facilities. Includes each booking's latest Payment status alongside its BookingStatus
    // (Dev-Docs: the two are deliberately separate fields, never conflated).
    public async Task<IActionResult> Bookings(string? status)
    {
        ViewData["Title"] = "Bookings";
        ViewData["AdminRole"] = AdminRole.Chief;
        ViewBag.SelectedStatus = status;

        var ownedListingIds = GetOwnedListingsQuery().Select(l => l.Id);
        var bookingsQuery = db.Bookings
            .Where(b => ownedListingIds.Contains(b.ListingId))
            .Include(b => b.Listing)
            .Include(b => b.User)
            .AsQueryable();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var parsedStatus))
        {
            bookingsQuery = bookingsQuery.Where(b => b.Status == parsedStatus);
        }

        var bookings = await bookingsQuery.OrderByDescending(b => b.Date).ThenByDescending(b => b.StartTime).Take(200).ToListAsync();

        var bookingIds = bookings.Select(b => b.Id).ToList();
        var payments = await db.Payments
            .Where(p => p.ReferenceType == PaymentReferenceType.Booking && bookingIds.Contains(p.ReferenceId))
            .ToListAsync();
        ViewBag.LatestPaymentByBookingId = payments
            .GroupBy(p => p.ReferenceId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.CreatedAt).First());

        return View(bookings);
    }

    public async Task<IActionResult> Listings()
    {
        ViewData["Title"] = "Listings";
        ViewData["AdminRole"] = AdminRole.Chief;

        var listings = await GetOwnedListingsQuery().Include(l => l.Facility).OrderBy(l => l.Name).ToListAsync();
        return View(listings);
    }

    [HttpGet]
    public async Task<IActionResult> EditListing(int id)
    {
        ViewData["AdminRole"] = AdminRole.Chief;

        var listing = await GetOwnedListingsQuery().FirstOrDefaultAsync(l => l.Id == id);
        if (listing is null)
        {
            return NotFound();
        }

        var prices = await GetLatestPricesAsync(id);
        ViewBag.TimeSlots = await db.ListingTimeSlots.Where(t => t.ListingId == id).OrderBy(t => t.StartTime).ToListAsync();
        return View(new EditListingViewModel
        {
            ListingId = listing.Id,
            ListingName = listing.Name,
            Capacity = listing.Capacity,
            IsActive = listing.IsActive,
            CpoSailorPrice = prices.GetValueOrDefault(CustomerCategory.CpoSailor, 0m),
            OfficerPrice = prices.GetValueOrDefault(CustomerCategory.Officer, 0m),
            CivilianPrice = prices.GetValueOrDefault(CustomerCategory.Civilian, 0m),
            AccessInstructions = listing.AccessInstructions
        });
    }

    // §37 "Change timings" — slots are soft-toggled (IsActive), never deleted, matching every
    // other status-transition-only entity in this codebase. AddTimeSlot/ToggleTimeSlot are
    // separate small actions rather than folded into the EditListingViewModel form, matching
    // the existing pattern of AssignListings/VerifyDocument being their own posts.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTimeSlot(int listingId, TimeOnly start, TimeOnly end)
    {
        var listing = await GetOwnedListingsQuery().FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is null)
        {
            return NotFound();
        }
        if (end <= start)
        {
            TempData["ReviewError"] = "End time must be after start time.";
            return RedirectToAction(nameof(EditListing), new { id = listingId });
        }

        db.ListingTimeSlots.Add(new ListingTimeSlot { ListingId = listingId, StartTime = start, EndTime = end });
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "ListingTimeSlotAdded", "Listing", listingId,
            newState: $"{start:h\\:mm tt} - {end:h\\:mm tt}");

        return RedirectToAction(nameof(EditListing), new { id = listingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleTimeSlot(int id, int listingId)
    {
        var listing = await GetOwnedListingsQuery().FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is null)
        {
            return NotFound();
        }

        var slot = await db.ListingTimeSlots.FirstOrDefaultAsync(t => t.Id == id && t.ListingId == listingId);
        if (slot is not null)
        {
            slot.IsActive = !slot.IsActive;
            await db.SaveChangesAsync();
            await audit.LogAsync(User, "ListingTimeSlotToggled", "Listing", listingId,
                newState: $"{slot.StartTime:h\\:mm tt}-{slot.EndTime:h\\:mm tt} Active={slot.IsActive}");
        }

        return RedirectToAction(nameof(EditListing), new { id = listingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditListing(EditListingViewModel model)
    {
        ViewData["AdminRole"] = AdminRole.Chief;

        var listing = await GetOwnedListingsQuery().FirstOrDefaultAsync(l => l.Id == model.ListingId);
        if (listing is null)
        {
            return NotFound();
        }
        model.ListingName = listing.Name;

        if (!ModelState.IsValid)
        {
            ViewBag.TimeSlots = await db.ListingTimeSlots.Where(t => t.ListingId == listing.Id).OrderBy(t => t.StartTime).ToListAsync();
            return View(model);
        }

        listing.Capacity = model.Capacity;
        listing.IsActive = model.IsActive;
        listing.AccessInstructions = string.IsNullOrWhiteSpace(model.AccessInstructions) ? null : model.AccessInstructions.Trim();

        // New Pricing rows are inserted rather than mutating existing ones — BookingService
        // always resolves the most recent EffectiveFrom row for new bookings, while already
        //-created Bookings keep their own price snapshot regardless (§46/§54.28).
        db.Pricings.AddRange(
            new Pricing { ListingId = listing.Id, Category = CustomerCategory.CpoSailor, IsMemberPrice = false, Price = model.CpoSailorPrice },
            new Pricing { ListingId = listing.Id, Category = CustomerCategory.Officer, IsMemberPrice = false, Price = model.OfficerPrice },
            new Pricing { ListingId = listing.Id, Category = CustomerCategory.Civilian, IsMemberPrice = false, Price = model.CivilianPrice });

        await db.SaveChangesAsync();
        await audit.LogAsync(User, "ListingUpdated", "Listing", listing.Id,
            newState: $"Capacity={model.Capacity?.ToString() ?? "unlimited"}, Active={model.IsActive}, Prices=B{model.CpoSailorPrice}/M{model.OfficerPrice}/O{model.CivilianPrice}");

        TempData["ReviewSuccess"] = $"{listing.Name} updated.";
        return RedirectToAction(nameof(Listings));
    }

    public async Task<IActionResult> Facilities()
    {
        ViewData["Title"] = "My Facilities";
        ViewData["AdminRole"] = AdminRole.Chief;

        var facilities = await db.Facilities
            .Where(f => f.ChiefAccountId == CurrentChiefId)
            .Include(f => f.Listings)
            .OrderBy(f => f.Name)
            .ToListAsync();
        return View(facilities);
    }

    public async Task<IActionResult> Memberships()
    {
        ViewData["Title"] = "Memberships";
        ViewData["AdminRole"] = AdminRole.Chief;

        var facilityTypes = await db.Facilities
            .Where(f => f.ChiefAccountId == CurrentChiefId)
            .Select(f => f.CoveredByMembership)
            .Distinct()
            .ToListAsync();

        var plans = await db.MembershipPlans
            .Where(p => facilityTypes.Contains(p.Type))
            .OrderBy(p => p.Name)
            .ToListAsync();

        var planIds = plans.Select(p => p.Id).ToList();
        var memberships = await db.Memberships
            .Include(m => m.User)
            .Include(m => m.Plan)
            .Where(m => planIds.Contains(m.PlanId))
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        ViewBag.Memberships = memberships;
        return View(plans);
    }

    private IQueryable<Listing> GetOwnedListingsQuery() =>
        db.Listings.Where(l => db.Facilities.Any(f => f.Id == l.FacilityId && f.ChiefAccountId == CurrentChiefId));

    private async Task<Dictionary<CustomerCategory, decimal>> GetLatestPricesAsync(int listingId)
    {
        var allPrices = await db.Pricings
            .Where(p => p.ListingId == listingId && !p.IsMemberPrice)
            .OrderByDescending(p => p.EffectiveFrom)
            .ToListAsync();

        return allPrices
            .GroupBy(p => p.Category)
            .ToDictionary(g => g.Key, g => g.First().Price);
    }

    private async Task<MembershipApplication?> GetReviewableApplicationAsync(int applicationId)
    {
        var membershipTypes = await db.Facilities
            .Where(f => f.ChiefAccountId == CurrentChiefId)
            .Select(f => f.CoveredByMembership)
            .Distinct()
            .ToListAsync();

        return await db.MembershipApplications
            .Include(a => a.Plan)
            .Include(a => a.User)
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId && membershipTypes.Contains(a.Plan!.Type));
    }
}
