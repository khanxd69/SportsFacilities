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

// Phase 9 (Dev-Docs architecture-checkpoint.md §1): add/view family members. CPO/Sailor and
// Officer only (§6A.5 — Civilians never get this), and only once they have an active,
// family-enabled membership (§6A.3) — nothing can reach Active status until Phase 12 builds
// real approval, so this stays a genuinely blocked empty state for most users; DevToolsController
// exists purely to exercise this page during development.
[Authorize(Policy = AuthPolicies.Customer)]
[AppShell]
public class FamilyMembersController(ApplicationDbContext db) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        var isCategoryEligible = user!.Category is CustomerCategory.CpoSailor or CustomerCategory.Officer;

        Membership? membership = null;
        List<FamilyMember> familyMembers = [];

        if (isCategoryEligible)
        {
            membership = await db.Memberships
                .FirstOrDefaultAsync(m => m.UserId == CurrentUserId
                    && m.IsFamilyEnabled
                    && m.Status == MembershipStatus.Active);

            if (membership is not null)
            {
                familyMembers = await db.FamilyMembers
                    .Where(f => f.MembershipId == membership.Id)
                    .OrderBy(f => f.Name)
                    .ToListAsync();
            }
        }

        return View(new FamilyMembersIndexViewModel
        {
            IsCategoryEligible = isCategoryEligible,
            FamilyEnabledMembership = membership,
            FamilyMembers = familyMembers
        });
    }

    [HttpGet]
    public async Task<IActionResult> Add()
    {
        var membership = await GetEligibleMembershipAsync();
        if (membership is null)
        {
            return RedirectToAction(nameof(Index));
        }
        return View(new AddFamilyMemberViewModel { MembershipId = membership.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddFamilyMemberViewModel model)
    {
        var membership = await GetEligibleMembershipAsync();
        if (membership is null || membership.Id != model.MembershipId)
        {
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        db.FamilyMembers.Add(new FamilyMember
        {
            MembershipId = membership.Id,
            Name = model.Name,
            Relationship = model.Relationship,
            MemberCardCode = MemberIdGenerator.NextFamilyCardCode(db)
        });
        await db.SaveChangesAsync();

        TempData["FamilyMemberAdded"] = true;
        return RedirectToAction(nameof(Index));
    }

    private async Task<Membership?> GetEligibleMembershipAsync()
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        if (user!.Category is not (CustomerCategory.CpoSailor or CustomerCategory.Officer))
        {
            return null;
        }

        return await db.Memberships.FirstOrDefaultAsync(m => m.UserId == CurrentUserId
            && m.IsFamilyEnabled
            && m.Status == MembershipStatus.Active);
    }
}
