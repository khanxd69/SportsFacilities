namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §13/§37 — "Change timings" was a Chief capability the schema didn't support yet;
// the prototype used one fixed 4-slot schedule (Constants/BookingSlots.Daily) for every
// listing. This makes the schedule per-listing and Chief-editable. Existing listings are
// seeded with the old fixed times (Data/DbSeeder.cs) so behavior is unchanged until a Chief
// actually edits a listing's slots.
public class ListingTimeSlot
{
    public int Id { get; set; }

    public int ListingId { get; set; }
    public Listing? Listing { get; set; }

    public required TimeOnly StartTime { get; set; }
    public required TimeOnly EndTime { get; set; }
    public bool IsActive { get; set; } = true;
}
