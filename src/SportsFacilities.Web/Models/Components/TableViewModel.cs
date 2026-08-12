namespace SportsFacilities.Web.Models.Components;

// Simple headers/rows contract for the shared _Table partial. Every admin/staff listing
// screen (members, bookings, applications, staff, ...) shapes its data down to this before
// rendering, rather than each screen writing its own <table> markup.
public class TableViewModel
{
    public required IReadOnlyList<string> Headers { get; init; }
    public required IReadOnlyList<IReadOnlyList<string>> Rows { get; init; }
    public string? EmptyMessage { get; init; } = "No records to display.";
}
