using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Memberships;

public class PlanCardViewModel
{
    public required MembershipPlan Plan { get; init; }
    public required bool IsEligible { get; init; }
    public MembershipApplication? ExistingApplication { get; init; }
    public Membership? ExistingMembership { get; init; }
    public Payment? LatestPayment { get; init; }

    // Real Facilities (with their Listings) whose CoveredByMembership matches this plan's
    // Type — drives the "Amenities Included" card summary and the detail-view breakdown.
    public required List<Facility> IncludedFacilities { get; init; }
}
