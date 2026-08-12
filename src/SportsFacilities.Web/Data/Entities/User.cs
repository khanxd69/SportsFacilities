using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// A customer account — Bachelor Student, Master Student, or Outsider (Dev-Docs §6, §6A, §48).
// Internal roles (Head of Sports/Chief/Staff) are a separate AdminAccount table, never this one.
public class User
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PhoneNumber { get; set; }
    public required CustomerCategory Category { get; set; }

    // Required for Bachelor/Master Students, null for Outsiders (§6A.2).
    public string? PNumber { get; set; }
    public string? Designation { get; set; }

    public required string PasswordHash { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
