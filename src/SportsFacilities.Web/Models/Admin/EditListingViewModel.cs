using System.ComponentModel.DataAnnotations;

namespace SportsFacilities.Web.Models.Admin;

// Dev-Docs §37 (Chief: "Change pricing", "Change timings", "Edit assigned listings").
// Timings (the fixed 4 daily slots, §13) aren't per-listing configurable in this prototype —
// only capacity, active status, and per-category pricing are editable here.
public class EditListingViewModel
{
    public int ListingId { get; set; }
    public string ListingName { get; set; } = string.Empty;

    [Range(1, 1000, ErrorMessage = "Capacity must be a positive number, or leave blank for unlimited.")]
    public int? Capacity { get; set; }

    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "Bachelor Student price is required.")]
    [Range(0, 1000000, ErrorMessage = "Enter a valid price.")]
    public decimal BachelorPrice { get; set; }

    [Required(ErrorMessage = "Master Student price is required.")]
    [Range(0, 1000000, ErrorMessage = "Enter a valid price.")]
    public decimal MasterPrice { get; set; }

    [Required(ErrorMessage = "Outsider price is required.")]
    [Range(0, 1000000, ErrorMessage = "Enter a valid price.")]
    public decimal OutsiderPrice { get; set; }
}
