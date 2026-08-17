using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Admin;

// Shared shape for SoSportsController.Attendance (read-only, all facilities) and
// ChiefController.Attendance (their own facility/facilities, with edit capability) — same
// facility-tabbed / today's-staff / monthly-summary structure, rendered by each controller's
// own view since only the Chief one needs the mark-attendance form.
public class AttendanceViewModel
{
    public required List<Facility> Facilities { get; init; }
    public int? SelectedFacilityId { get; init; }
    public string? StaffName { get; init; }
    public required int Month { get; init; }
    public required int Year { get; init; }
    public required List<AttendanceRow> TodayRows { get; init; }
    public required List<MonthlyAttendanceSummary> MonthlyRows { get; init; }
}

// One row of the "today's staff" table — pairs a Staff account with today's Attendance row,
// if one has been created yet (self check-in or a Chief's manual mark).
public class AttendanceRow
{
    public required AdminAccount Staff { get; init; }
    public Attendance? Record { get; init; }
}

// One row of the monthly summary table — a staff member's Present/Absent day counts for the
// selected month (days with no Attendance row at all aren't counted either way).
public class MonthlyAttendanceSummary
{
    public required AdminAccount Staff { get; init; }
    public required int PresentDays { get; init; }
    public required int AbsentDays { get; init; }
}
