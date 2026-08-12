namespace SportsFacilities.Web.Constants;

// Dev-Docs §6A.4 — a family member's own access status, separate from the primary
// membership's lifecycle status. No distinct sub-states are described in the spec beyond
// this, since family access generally rides on the primary membership being active.
public enum FamilyMemberStatus
{
    Active,
    Inactive
}
