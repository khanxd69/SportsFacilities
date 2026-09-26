using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Models.Memberships;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Phase 8 (Dev-Docs architecture-checkpoint.md §1): plan discovery, application submission,
// document upload, status tracking. Deliberately stops there — reviewing/approving an
// application and verifying physical documents is Chief/Head of Sports territory (§24, §26,
// §33), and that admin tooling doesn't exist until Phase 12. An application created here can
// never move past "Submitted" yet; that's expected, not a bug.
[Authorize(Policy = AuthPolicies.Customer)]
[AppShell]
public class MembershipsController(ApplicationDbContext db, DocumentStorageService storage) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        var plans = await db.MembershipPlans.Where(p => p.IsActive).OrderBy(p => p.Type).ToListAsync();
        var facilities = await db.Facilities.Where(f => f.IsActive).Include(f => f.Listings).ToListAsync();

        var applications = await db.MembershipApplications
            .Where(a => a.UserId == CurrentUserId)
            .ToListAsync();
        var memberships = await db.Memberships
            .Where(m => m.UserId == CurrentUserId)
            .ToListAsync();

        var membershipIds = memberships.Select(m => m.Id).ToList();
        var payments = await db.Payments
            .Where(p => p.ReferenceType == PaymentReferenceType.Membership && membershipIds.Contains(p.ReferenceId))
            .ToListAsync();
        var latestPaymentByMembershipId = payments
            .GroupBy(p => p.ReferenceId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.CreatedAt).First());

        var cards = plans.Select(plan =>
        {
            var membership = memberships.FirstOrDefault(m => m.PlanId == plan.Id);
            return new PlanCardViewModel
            {
                Plan = plan,
                IsEligible = plan.RestrictedToCategory is null || plan.RestrictedToCategory == user!.Category,
                ExistingApplication = applications
                    .Where(a => a.PlanId == plan.Id)
                    .OrderByDescending(a => a.SubmittedAt)
                    .FirstOrDefault(),
                ExistingMembership = membership,
                LatestPayment = membership is not null ? latestPaymentByMembershipId.GetValueOrDefault(membership.Id) : null,
                IncludedFacilities = facilities.Where(f => f.CoveredByMembership == plan.Type).OrderBy(f => f.Name).ToList()
            };
        }).ToList();

        return View(cards);
    }

    [HttpGet]
    [AppShell]
    public async Task<IActionResult> Details(int id)
    {
        var plan = await db.MembershipPlans.FindAsync(id);
        if (plan is null || !plan.IsActive)
        {
            return NotFound();
        }

        var user = await db.Users.FindAsync(CurrentUserId);
        var facilities = await db.Facilities
            .Where(f => f.IsActive && f.CoveredByMembership == plan.Type)
            .Include(f => f.Listings)
            .OrderBy(f => f.Name)
            .ToListAsync();

        var existingApplication = await db.MembershipApplications
            .Where(a => a.UserId == CurrentUserId && a.PlanId == plan.Id)
            .OrderByDescending(a => a.SubmittedAt)
            .FirstOrDefaultAsync();

        var existingMembership = await db.Memberships
            .Where(m => m.UserId == CurrentUserId && m.PlanId == plan.Id)
            .FirstOrDefaultAsync();

        Payment? latestPayment = null;
        if (existingMembership is not null)
        {
            latestPayment = await db.Payments
                .Where(p => p.ReferenceType == PaymentReferenceType.Membership && p.ReferenceId == existingMembership.Id)
                .OrderByDescending(p => p.CreatedAt)
                .FirstOrDefaultAsync();
        }

        var card = new PlanCardViewModel
        {
            Plan = plan,
            IsEligible = plan.RestrictedToCategory is null || plan.RestrictedToCategory == user!.Category,
            ExistingApplication = existingApplication,
            ExistingMembership = existingMembership,
            LatestPayment = latestPayment,
            IncludedFacilities = facilities
        };

        return View(card);
    }

    [HttpGet]
    [AppShell]
    public async Task<IActionResult> Apply(int planId)
    {
        var (plan, error) = await ValidateEligibilityAsync(planId);
        if (error is not null)
        {
            TempData["MembershipError"] = error;
            return RedirectToAction(nameof(Index));
        }

        return View(new ApplyViewModel { PlanId = plan!.Id, PlanName = plan.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AppShell]
    public async Task<IActionResult> Apply(ApplyViewModel model)
    {
        var (plan, error) = await ValidateEligibilityAsync(model.PlanId);
        if (error is not null)
        {
            TempData["MembershipError"] = error;
            return RedirectToAction(nameof(Index));
        }
        model.PlanName = plan!.Name;

        foreach (var (file, fieldName) in new[] { (model.CnicFile, nameof(model.CnicFile)), (model.MedicalFile, nameof(model.MedicalFile)) })
        {
            if (file is not null && !storage.IsAllowed(file))
            {
                ModelState.AddModelError(fieldName, "Only PDF, JPG, or PNG files up to 5MB are accepted.");
            }
        }
        if (model.OtherFile is not null && !storage.IsAllowed(model.OtherFile))
        {
            ModelState.AddModelError(nameof(model.OtherFile), "Only PDF, JPG, or PNG files up to 5MB are accepted.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var application = new MembershipApplication
        {
            UserId = CurrentUserId,
            PlanId = model.PlanId,
            Status = MembershipApplicationStatus.Submitted
        };
        db.MembershipApplications.Add(application);
        await db.SaveChangesAsync();

        await SaveDocumentAsync(application.Id, model.CnicFile!, DocumentType.Cnic);
        await SaveDocumentAsync(application.Id, model.MedicalFile!, DocumentType.Medical);
        if (model.OtherFile is not null)
        {
            await SaveDocumentAsync(application.Id, model.OtherFile, DocumentType.Other);
        }

        TempData["MembershipApplied"] = true;
        return RedirectToAction(nameof(MyApplications));
    }

    [AppShell]
    public async Task<IActionResult> MyApplications()
    {
        var applications = await db.MembershipApplications
            .Include(a => a.Plan)
            .Include(a => a.Documents)
            .Where(a => a.UserId == CurrentUserId)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();
        return View(applications);
    }

    // "My Membership" as its own page: only the Membership rows belonging to the signed-in
    // customer, never the available plans (that's Index). Memberships themselves are created by
    // Chief approval, so this page can legitimately be empty for a customer who has only
    // applied — hence the empty state pointing back at Index.
    [AppShell]
    public async Task<IActionResult> MyMembership()
    {
        var memberships = await db.Memberships
            .Include(m => m.Plan)
            .Where(m => m.UserId == CurrentUserId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .ToListAsync();
        return View(memberships);
    }

    private async Task<(MembershipPlan? Plan, string? Error)> ValidateEligibilityAsync(int planId)
    {
        var plan = await db.MembershipPlans.FindAsync(planId);
        if (plan is null || !plan.IsActive)
        {
            return (null, "That membership plan isn't available.");
        }

        var user = await db.Users.FindAsync(CurrentUserId);
        if (plan.RestrictedToCategory is not null && plan.RestrictedToCategory != user!.Category)
        {
            return (null, $"{plan.Name} isn't available for your account category.");
        }

        var hasActiveApplication = await db.MembershipApplications.AnyAsync(a =>
            a.UserId == CurrentUserId && a.PlanId == planId
            && a.Status != MembershipApplicationStatus.Rejected);
        if (hasActiveApplication)
        {
            return (null, "You already have an application in progress for this plan.");
        }

        return (plan, null);
    }

    private async Task SaveDocumentAsync(int applicationId, IFormFile file, DocumentType type)
    {
        var storedPath = await storage.SaveAsync(applicationId, file);
        db.Documents.Add(new Document
        {
            ApplicationId = applicationId,
            Type = type,
            FileName = file.FileName,
            StoredPath = storedPath,
            ContentType = file.ContentType,
            FileSizeBytes = file.Length
        });
        await db.SaveChangesAsync();
    }
}
