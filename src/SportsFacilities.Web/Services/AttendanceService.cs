using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Models.Admin;

namespace SportsFacilities.Web.Services;

// Shared query logic behind SoSportsController.Attendance (read-only, system-wide) and
// ChiefController.Attendance (own facility, with edit) — both render the same
// today's-staff + monthly-summary shape, just scoped to a different staff set.
public class AttendanceService(ApplicationDbContext db)
{
    public async Task<(List<AttendanceRow> TodayRows, List<MonthlyAttendanceSummary> MonthlyRows)> BuildAsync(
        List<AdminAccount> staff, int month, int year)
    {
        var staffIds = staff.Select(s => s.Id).ToList();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var todayRecords = await db.Attendances
            .Where(a => staffIds.Contains(a.StaffAccountId) && a.Date == today)
            .ToDictionaryAsync(a => a.StaffAccountId);

        var todayRows = staff
            .Select(s => new AttendanceRow { Staff = s, Record = todayRecords.GetValueOrDefault(s.Id) })
            .ToList();

        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var monthRecords = await db.Attendances
            .Where(a => staffIds.Contains(a.StaffAccountId) && a.Date >= monthStart && a.Date < monthEnd)
            .ToListAsync();

        var monthlyRows = staff.Select(s =>
        {
            var records = monthRecords.Where(r => r.StaffAccountId == s.Id).ToList();
            return new MonthlyAttendanceSummary
            {
                Staff = s,
                PresentDays = records.Count(r => r.Status == AttendanceStatus.Present),
                AbsentDays = records.Count(r => r.Status == AttendanceStatus.Absent)
            };
        }).ToList();

        return (todayRows, monthlyRows);
    }
}
