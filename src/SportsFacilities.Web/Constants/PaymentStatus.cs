namespace SportsFacilities.Web.Constants;

// Cash payments recorded by Staff/Chief are Completed the moment they're entered — there's
// no pending/failed state for cash. Pending/Failed/Refunded exist for schema completeness
// (Phase 10's online gateway will actually use them) but aren't reachable yet.
public enum PaymentStatus
{
    Completed,
    Pending,
    Failed,
    Refunded
}
