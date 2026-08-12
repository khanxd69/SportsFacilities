namespace SportsFacilities.Web.Constants;

// Dev-Docs §7, §29 — status transitions only, membership records are never hard-deleted (§54.17).
// Cancelled only applies pre-activation; an Active membership cannot be cancelled (§54.16).
public enum MembershipStatus
{
    Pending,
    Active,
    Expired,
    GracePeriod,
    Inactive,
    Rejected,
    Cancelled
}
