using System.ComponentModel.DataAnnotations;

namespace SportsFacilities.Web.Models.Admin;

// Dev-Docs §37 (Chief: "Change pricing", "Change timings", "Edit assigned listings").
// Capacity/status/pricing live on this view model; per-listing time slots (ListingTimeSlot)
// are managed by separate small actions (AddTimeSlot/ToggleTimeSlot) and rendered from
// ViewBag.TimeSlots in the same view rather than folded into this form.
public class EditListingViewModel
{
    public int ListingId { get; set; }
    public string ListingName { get; set; } = string.Empty;

    [Range(1, 1000, ErrorMessage = "Capacity must be a positive number, or leave blank for unlimited.")]
    public int? Capacity { get; set; }

    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "CPO / Sailor price is required.")]
    [Range(0, 1000000, ErrorMessage = "Enter a valid price.")]
    public decimal CpoSailorPrice { get; set; }

    [Required(ErrorMessage = "Officer price is required.")]
    [Range(0, 1000000, ErrorMessage = "Enter a valid price.")]
    public decimal OfficerPrice { get; set; }

    [Required(ErrorMessage = "Civilian price is required.")]
    [Range(0, 1000000, ErrorMessage = "Enter a valid price.")]
    public decimal CivilianPrice { get; set; }

    // Optional — only meaningful for informational (non-bookable) listings like Golf's, where
    // there's a real access procedure to communicate but no booking flow to attach it to.
    [MaxLength(2000, ErrorMessage = "Keep access instructions under 2000 characters.")]
    public string? AccessInstructions { get; set; }
}
