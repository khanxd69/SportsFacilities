using System.ComponentModel.DataAnnotations;
using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Models.Dashboard;

public class ProfileViewModel
{
    // Read-only display fields — identity references, not user-editable.
    public string Email { get; set; } = string.Empty;
    public CustomerCategory Category { get; set; }
    public string? PNumber { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string PhoneNumber { get; set; } = string.Empty;

    // Only meaningful for Bachelor/Master Students.
    public string? Designation { get; set; }
}
