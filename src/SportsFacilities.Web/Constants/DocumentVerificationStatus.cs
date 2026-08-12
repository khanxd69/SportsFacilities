namespace SportsFacilities.Web.Constants;

// Dev-Docs §25/§26 — verification is Chief-only, which doesn't exist until Phase 12.
// Every document uploaded in Phase 8 stays at Submitted.
public enum DocumentVerificationStatus
{
    Submitted,
    Verified,
    Rejected,
    RequiresCorrection
}
