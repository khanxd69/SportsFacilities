namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §4/§48. Capacity is nullable — only set where the spec actually gives a number
// (Gym = 30 per §14); everywhere else is left unset rather than inventing a figure.
// Individual court/resource allocation is explicitly out of scope for the prototype (§52),
// so a listing here is one bookable "thing," not a set of numbered courts.
public class Listing
{
    public int Id { get; set; }
    public int FacilityId { get; set; }
    public Facility? Facility { get; set; }

    public required string Name { get; set; }
    public int? Capacity { get; set; }
    public bool IsActive { get; set; } = true;

    // Free-text procedure/access notes for listings shown informationally rather than booked
    // (Golf's course access procedure, dress code, etc.) — timings themselves already come
    // from ListingTimeSlot, seeded for every listing including non-bookable ones; this is only
    // for text a time-slot table can't express. Chief-editable, optional.
    public string? AccessInstructions { get; set; }
}
