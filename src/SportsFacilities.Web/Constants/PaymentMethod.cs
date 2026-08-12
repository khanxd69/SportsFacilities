namespace SportsFacilities.Web.Constants;

// Dev-Docs §42. Online requires a real bank/payment gateway (Phase 10 — deferred by the
// user, no API integration yet), so only Cash is actually reachable right now.
public enum PaymentMethod
{
    Online,
    Cash
}
