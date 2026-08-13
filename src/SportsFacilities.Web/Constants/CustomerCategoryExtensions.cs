namespace SportsFacilities.Web.Constants;

// Display-formatting layer — CustomerCategory's own member names (CpoSailor/Officer/Civilian)
// already carry the naval terminology as of the 2026-08-13 code-level rename, but "CPO / Sailor"
// isn't a valid C# identifier (slash), so this still formats the user-facing string.
public static class CustomerCategoryExtensions
{
    public static string DisplayName(this CustomerCategory category) => category switch
    {
        CustomerCategory.CpoSailor => "CPO / Sailor",
        CustomerCategory.Officer => "Officer",
        CustomerCategory.Civilian => "Civilian",
        _ => category.ToString()
    };
}
