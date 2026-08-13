namespace SportsFacilities.Web.Constants;

// Display-formatting layer — see CustomerCategoryExtensions. AdminRole.SoSports already
// carries the naval terminology (renamed 2026-08-13), but "S/O Sports" (slash + space) isn't
// a valid C# identifier, so this still formats the user-facing string.
public static class AdminRoleExtensions
{
    public static string DisplayName(this AdminRole role) => role switch
    {
        AdminRole.SoSports => "S/O Sports",
        AdminRole.Chief => "Chief",
        AdminRole.Staff => "Staff",
        _ => role.ToString()
    };
}
