namespace SportsFacilities.Web.Constants;

// Named authorization policies, checked against the "AccountType" claim set at sign-in
// (AccountController). Customer and Admin accounts live in separate tables (User vs
// AdminAccount) and must never be able to reach each other's pages.
public static class AuthPolicies
{
    public const string Customer = "CustomerOnly";
    public const string Admin = "AdminOnly";
}
