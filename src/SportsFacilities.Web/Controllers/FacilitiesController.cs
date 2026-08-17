using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Controllers;

// Public discovery only (Phase 6, Dev-Docs architecture-checkpoint.md §1). No booking here —
// that's Phase 7 — and no create/edit — that's Phase 12-13 (Chief/Head of Sports).
public class FacilitiesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var facilities = await db.Facilities
            .Where(f => f.IsActive)
            .Include(f => f.Listings)
            .OrderBy(f => f.Name)
            .ToListAsync();
        return View(facilities);
    }

    public async Task<IActionResult> Details(int id)
    {
        var facility = await db.Facilities
            .Include(f => f.Listings)
            .FirstOrDefaultAsync(f => f.Id == id && f.IsActive);

        if (facility is null)
        {
            return NotFound();
        }

        // Non-bookable listings (Golf) show real timings read-only instead of a Book Now
        // button — same ListingTimeSlot data every listing already has, just never surfaced
        // where booking isn't offered.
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
}
