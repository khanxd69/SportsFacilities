using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Models.Memberships;

public class FamilyMembersIndexViewModel
{
    public required bool IsCategoryEligible { get; init; }
    public Membership? FamilyEnabledMembership { get; init; }
    public IReadOnlyList<FamilyMember> FamilyMembers { get; init; } = [];
}
