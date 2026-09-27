using System.ComponentModel.DataAnnotations.Schema;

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

    // The seeded listing is the indoor box-cricket court, but an already-populated database still
    // calls that row "Cricket", which reads as the same thing as the separate "Cricket Ground"
    // listing right next to it. Customers should only ever see "Box Cricket", so the rename is
    // applied here in the read model rather than by editing the row: DbSeeder only runs on an
    // empty database, so a data edit would fix new installs and leave existing ones showing the
    // old name. The Chief/S-O Sports listing screens keep using Name so the underlying row is
    // still identifiable and editable.
    //
    // Exact match on purpose — "Cricket Ground" is a genuinely different ground and is not a key
    // in this table, so it passes through unchanged and keeps its own photo.
    private static readonly Dictionary<string, string> CustomerFacingNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cricket"] = "Box Cricket"
    };

    // Name shown to customers. Equal to Name unless this listing is in the table above. The
    // customer-facing views render this instead of Name, and pass it to SportImageCatalog, so the
    // displayed label and the displayed photo can never disagree.
    [NotMapped]
    public string CustomerFacingName =>
        !string.IsNullOrWhiteSpace(Name) && CustomerFacingNames.TryGetValue(Name.Trim(), out var display)
            ? display
            : Name;
}
