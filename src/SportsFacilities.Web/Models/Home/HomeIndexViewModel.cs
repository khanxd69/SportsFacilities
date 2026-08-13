using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Home;

// Landing page stats strip — all real counts from the DB, no fabricated figures.
public class HomeIndexViewModel
{
    public required IReadOnlyList<Facility> Facilities { get; init; }
    public required int FacilityCount { get; init; }
    public required int ListingCount { get; init; }
    public required int MembershipPlanCount { get; init; }
    public required int ConfirmedBookingCount { get; init; }
}
