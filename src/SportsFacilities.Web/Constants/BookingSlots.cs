namespace SportsFacilities.Web.Constants;

// Dev-Docs §13 — the general sports booking system uses these 4 fixed hourly slots for
// every bookable listing. The prototype doesn't support per-listing custom schedules.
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
