using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Memberships;

public class PlanCardViewModel
{
    public required MembershipPlan Plan { get; init; }
    public required bool IsEligible { get; init; }
    public MembershipApplication? ExistingApplication { get; init; }
    public Membership? ExistingMembership { get; init; }
    public Payment? LatestPayment { get; init; }
}
