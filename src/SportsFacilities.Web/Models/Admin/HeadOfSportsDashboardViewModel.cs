using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Admin;

// Dev-Docs §34. Revenue is computed from Booking.Price / MembershipPlan.BasePrice directly
// rather than summed from Payments — Payments only exist for Staff-recorded cash
// transactions so far (§10.3/Phase 10 note), while every Booking/Membership already carries
// its own authoritative price regardless of whether a Payment row exists.
public class HeadOfSportsDashboardViewModel
{
    public required int TotalMembers { get; init; }
    public required int ActiveMemberships { get; init; }
    public required int PendingApplications { get; init; }
    public required int BookingsThisMonth { get; init; }
    public required decimal RevenueThisMonth { get; init; }
    public required IReadOnlyList<Booking> UpcomingBookings { get; init; }
    public required IReadOnlyList<(string FacilityName, int BookingCount)> FacilityUsage { get; init; }
    public required IReadOnlyList<(string Category, int Count)> CategoryDistribution { get; init; }
}
