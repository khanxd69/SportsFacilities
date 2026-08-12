namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §21/§37/§48 — Chief assigns Staff to specific listings; a Staff member only
// operates the listings they've been given, never their whole facility by default.
public class StaffListingPermission
{
    public int Id { get; set; }

    public int StaffAdminId { get; set; }
    public AdminAccount? StaffAdmin { get; set; }

    public int ListingId { get; set; }
    public Listing? Listing { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
