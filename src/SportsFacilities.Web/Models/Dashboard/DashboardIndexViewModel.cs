using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Dashboard;

public class DashboardIndexViewModel
{
    public required User User { get; init; }
    public required IReadOnlyList<Booking> UpcomingBookings { get; init; }
    public MembershipApplication? LatestMembershipApplication { get; init; }
}
