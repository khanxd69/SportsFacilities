namespace SportsFacilities.Web.Constants;

// Fixed for the life of an account — never converted between categories (Dev-Docs §6, §54.33).
// Naval-rebrand names (2026-08-13): CpoSailor was "Bachelor Student", Officer was "Master
// Student", Civilian was "Outsider" — renamed in code, not just display text, per explicit
// request. Underlying int values are unchanged (EF Core stores enums by ordinal), so no
// migration/data backfill was needed — see Constants/CustomerCategoryExtensions.cs for the
// user-facing "CPO / Sailor"/"S/O Sports"-style display formatting these bare names can't hold.
public enum CustomerCategory
{
    CpoSailor,
    Officer,
    Civilian
}
