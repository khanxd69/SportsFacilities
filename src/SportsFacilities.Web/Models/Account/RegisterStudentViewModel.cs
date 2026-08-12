using System.ComponentModel.DataAnnotations;
using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Models.Account;

public class RegisterStudentViewModel
{
    // Set from the route, not user input — which student category this form is for.
    public CustomerCategory Category { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "P Number is required for students.")]
    public string PNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Designation is required.")]
    public string Designation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string PhoneNumber { get; set; } = string.Empty;
}
