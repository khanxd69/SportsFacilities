using System.ComponentModel.DataAnnotations;
using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Models.Account;

// The role tab is cosmetic only (Dev-Docs architecture-checkpoint.md §6: "admin login
// (role sub-selector is UI-only)") — authentication always uses the AdminAccount's stored
// Role, never SelectedTab. Kept only so the form can re-select the right tab on a validation
// error; it is never trusted for authorization.
public class AdminLoginViewModel
{
    public AdminRole SelectedTab { get; set; } = AdminRole.HeadOfSports;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}
