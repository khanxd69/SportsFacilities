using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportsFacilities.Web.Models.Components;

namespace SportsFacilities.Web.Controllers;

// Dev-only reference page rendering every Phase 2 design-system component with sample data,
// so each one can be built and visually verified before any real feature page consumes it.
public class StyleGuideController : Controller
{
    public IActionResult Index()
    {
        ViewBag.CategoryOptions = new List<SelectListItem>
        {
            new("Bachelor Student", "bachelor"),
            new("Master Student", "master"),
            new("Outsider", "outsider")
        };

        ViewBag.SampleTable = new TableViewModel
        {
            Headers = ["Listing", "Facility", "Capacity", "Status"],
            Rows =
            [
                ["Badminton", "Gymnasium", "1 court", "Active"],
                ["18-Hole Golf Course", "Golf", "N/A", "Active"],
                ["Squash", "Squash & Outdoor Sports", "2 courts", "Active"]
            ]
        };

        return View();
    }
}
