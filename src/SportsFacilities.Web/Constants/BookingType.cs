namespace SportsFacilities.Web.Constants;

// Dev-Docs §15. MemberAccess = included membership-hours access, protected from being sold
// as a normal paid slot (§11, §54.10). Unused until real Memberships exist (Phase 8/9) — every
// booking created before then is Paid, since nobody in the system can be a member yet.
public enum BookingType
{
    Paid,
    MemberAccess
}
