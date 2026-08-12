namespace SportsFacilities.Web.Constants;

// Named authorization policies. Customer/Admin are checked against the "AccountType" claim;
// HeadOfSports/Chief additionally check the stored AdminAccount.Role claim (never a UI tab
// selection — see AccountController.AdminLogin). Customer and Admin accounts live in
// separate tables (User vs AdminAccount) and must never be able to reach each other's pages.
public static class AuthPolicies
{
    public const string Customer = "CustomerOnly";
    public const string Admin = "AdminOnly";
    public const string HeadOfSports = "HeadOfSportsOnly";
    public const string Chief = "ChiefOnly";
    public const string Staff = "StaffOnly";
}
