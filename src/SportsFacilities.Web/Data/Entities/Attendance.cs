namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §39/§54.30 — Staff self check-in/out, one row per staff member per day. `Source`
// anticipates the explicitly-deferred future biometric integration (§39) — every row created
// through this prototype's UI is "manual-prototype"; a biometric feed would write rows with a
// different Source value using this same table, no schema change needed.
public class Attendance
{
    public int Id { get; set; }

    public int StaffAccountId { get; set; }
    public AdminAccount? StaffAccount { get; set; }

    public DateOnly Date { get; set; }
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public string Source { get; set; } = "manual-prototype";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
