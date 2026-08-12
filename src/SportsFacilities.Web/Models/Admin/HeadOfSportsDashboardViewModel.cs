using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Admin;

// Dev-Docs §34. Revenue is summed from completed Payments (Cash + Online) now that a Payment
// row exists for every path, not just Staff-recorded cash — see HeadOfSportsController.Index.
public class HeadOfSportsDashboardViewModel
{
    public required int TotalMembers { get; init; }
    public required int ActiveMemberships { get; init; }
    public required int PendingApplications { get; init; }
    public required int BookingsThisMonth { get; init; }
    public required decimal RevenueThisMonth { get; init; }
    public required int StaffPresentToday { get; init; }
    public required IReadOnlyList<Booking> UpcomingBookings { get; init; }
    public required IReadOnlyList<(string FacilityName, int BookingCount)> FacilityUsage { get; init; }
    public required IReadOnlyList<(string Category, int Count)> CategoryDistribution { get; init; }
}
