using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Internal account — Head of Sports, Chief, or Staff. Never created through public signup
// (Dev-Docs §6D, §32, §48 "AdminAccounts" — separated from Users specifically so public
// registration can never reach this table).
public class AdminAccount
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required AdminRole Role { get; set; }
    public required string PasswordHash { get; set; }

    // Forces a password change after first login for accounts created with a temp password
    // (Chief accounts per §36; the seeded default Head of Sports account also starts true).
    public bool MustChangePassword { get; set; } = true;

    // Only set when Role == Staff (§22 "Staff: ... Chief"). A Staff member's facility is
    // derived via ChiefAdmin -> Facility.ChiefAccountId rather than duplicated here.
    public int? ChiefAdminId { get; set; }
    public AdminAccount? ChiefAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
