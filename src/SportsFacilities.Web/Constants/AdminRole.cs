namespace SportsFacilities.Web.Constants;

// Internally provisioned only — never selectable through public customer signup (Dev-Docs §6D, §32).
// SoSports was "HeadOfSports" before the 2026-08-13 naval rebrand — renamed in code, not just
// display text. Ordinal value unchanged (still first-declared = 0), so no DB migration needed.
public enum AdminRole
{
    SoSports,
    Chief,
    Staff
}
