using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §6A.3/§6A.4/§48. Hangs off a Membership, not directly off a User — a family
// member is a beneficiary of the primary student's specific membership, never an
// independent primary owner (§6A.4: "must not be treated as independent primary membership
// owners"). MemberCardCode extends the "MEM-XXXXXX" pattern from §31 with a "FAM-" prefix
// ([REC] — the spec confirms a separate card/member identity per family member but doesn't
// name a format).
public class FamilyMember
{
    public int Id { get; set; }

    public int MembershipId { get; set; }
    public Membership? Membership { get; set; }

    public required string Name { get; set; }
    public required FamilyRelationship Relationship { get; set; }

    // Permanent, system-generated, format "FAM-000001".
    public required string MemberCardCode { get; set; }

    public FamilyMemberStatus Status { get; set; } = FamilyMemberStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
