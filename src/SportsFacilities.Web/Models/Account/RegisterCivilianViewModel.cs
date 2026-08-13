using System.ComponentModel.DataAnnotations;

namespace SportsFacilities.Web.Models.Account;

// No P Number field — Civilians don't provide one (Dev-Docs §6A.2).
public class RegisterCivilianViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string PhoneNumber { get; set; } = string.Empty;
}
