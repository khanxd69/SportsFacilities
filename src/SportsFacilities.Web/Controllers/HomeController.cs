using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Models;
using SportsFacilities.Web.Models.Home;

namespace SportsFacilities.Web.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var facilities = await db.Facilities
            .Where(f => f.IsActive)
            .Include(f => f.Listings)
            .OrderBy(f => f.Name)
            .ToListAsync();

        // Landing page stats strip — all real counts, no fabricated figures.
        var listingCount = await db.Listings.CountAsync();
        var membershipPlanCount = await db.MembershipPlans.CountAsync(p => p.IsActive);
        var confirmedBookingCount = await db.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);

        return View(new HomeIndexViewModel
        {
            Facilities = facilities,
            FacilityCount = facilities.Count,
            ListingCount = listingCount,
            MembershipPlanCount = membershipPlanCount,
            ConfirmedBookingCount = confirmedBookingCount
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
