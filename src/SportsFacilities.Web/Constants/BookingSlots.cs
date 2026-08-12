namespace SportsFacilities.Web.Constants;

// Dev-Docs §13 — the original 4 fixed hourly slots. Now used only as the seed default for
// ListingTimeSlot (Data/DbSeeder.SeedDefaultTimeSlots) and as BookingService's fallback if a
// listing somehow has zero slot rows — actual per-listing schedules are DB-backed and
// Chief-editable (ChiefController.AddTimeSlot/ToggleTimeSlot).
public static class BookingSlots
{
    public static readonly IReadOnlyList<(TimeOnly Start, TimeOnly End)> Daily =
    [
        (new TimeOnly(16, 0), new TimeOnly(17, 0)),
        (new TimeOnly(17, 0), new TimeOnly(18, 0)),
        (new TimeOnly(18, 0), new TimeOnly(19, 0)),
        (new TimeOnly(19, 0), new TimeOnly(20, 0))
    ];

    // How far ahead a customer can book — not specified anywhere in Dev-Docs, chosen as a
    // practical default for the date picker (Staff booking restrictions in §20 only say
    // "today" and "future" with no upper bound either).
    public const int MaxDaysAhead = 14;

    // Dev-Docs §18 — normal user cancellation is disabled inside this window.
    public const int CancellationCutoffHours = 24;
}
