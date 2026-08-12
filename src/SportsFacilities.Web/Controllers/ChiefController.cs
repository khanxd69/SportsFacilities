using System.Security.Claims;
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

// Real Chief membership-application review (§24/§26), Staff management (§37), and listing
// pricing/capacity edit (§37). A Chief reviews applications whose plan's MembershipType
// matches any facility they're responsible for — Gymnasium Membership covers 2 facilities
// (§5), so if those facilities have different Chiefs, both currently see the same
// Gymnasium-type applications ([REC] interpretation — the spec doesn't assign a single owner
// for a membership type that spans facilities).
[Authorize(Policy = AuthPolicies.Chief)]
public class ChiefController(
    ApplicationDbContext db,
    IPasswordHasher<AdminAccount> adminPasswordHasher,
    IEmailSender emailSender,
    IWebHostEnvironment environment,
    AuditService audit,
    PaymentGatewayService gateway) : Controller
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
            IsFamilyEnabled = application.User!.Category is CustomerCategory.BachelorStudent or CustomerCategory.MasterStudent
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
        if (environment.IsDevelopment())
        {
            TempData["DevPassword"] = password;
        }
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
            BachelorPrice = prices.GetValueOrDefault(CustomerCategory.BachelorStudent, 0m),
            MasterPrice = prices.GetValueOrDefault(CustomerCategory.MasterStudent, 0m),
            OutsiderPrice = prices.GetValueOrDefault(CustomerCategory.Outsider, 0m)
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

        // New Pricing rows are inserted rather than mutating existing ones — BookingService
        // always resolves the most recent EffectiveFrom row for new bookings, while already
        //-created Bookings keep their own price snapshot regardless (§46/§54.28).
        db.Pricings.AddRange(
            new Pricing { ListingId = listing.Id, Category = CustomerCategory.BachelorStudent, IsMemberPrice = false, Price = model.BachelorPrice },
            new Pricing { ListingId = listing.Id, Category = CustomerCategory.MasterStudent, IsMemberPrice = false, Price = model.MasterPrice },
            new Pricing { ListingId = listing.Id, Category = CustomerCategory.Outsider, IsMemberPrice = false, Price = model.OutsiderPrice });

        await db.SaveChangesAsync();
        await audit.LogAsync(User, "ListingUpdated", "Listing", listing.Id,
            newState: $"Capacity={model.Capacity?.ToString() ?? "unlimited"}, Active={model.IsActive}, Prices=B{model.BachelorPrice}/M{model.MasterPrice}/O{model.OutsiderPrice}");

        TempData["ReviewSuccess"] = $"{listing.Name} updated.";
        return RedirectToAction(nameof(Listings));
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
