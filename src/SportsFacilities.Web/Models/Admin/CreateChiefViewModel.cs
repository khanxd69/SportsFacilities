using System.ComponentModel.DataAnnotations;

namespace SportsFacilities.Web.Models.Admin;

public class CreateChiefViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a facility.")]
    public int FacilityId { get; set; }
}
