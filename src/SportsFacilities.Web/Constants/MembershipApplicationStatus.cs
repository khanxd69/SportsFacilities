namespace SportsFacilities.Web.Constants;

// Dev-Docs §25/checkpoint §4 — the application's own review status, separate from the
// eventual Membership's lifecycle status (MembershipStatus). Approved/Rejected require a
// Chief/Head of Sports review action that doesn't exist until Phase 12 — every application
// created in Phase 8 stays at Submitted.
public enum MembershipApplicationStatus
{
    Submitted,
    UnderReview,
    RequiresCorrection,
    Approved,
    Rejected
}
