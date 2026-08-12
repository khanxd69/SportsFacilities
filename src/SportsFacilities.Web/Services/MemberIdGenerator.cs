using SportsFacilities.Web.Data;

namespace SportsFacilities.Web.Services;

// Dev-Docs §31 — permanent, system-generated Member IDs, format "MEM-000102". Family
// members get a separate card identity per §6A.3/§6A.4; "FAM-" prefix is a [REC] extension
// of the same pattern, no format is specified in the docs for family cards.
public static class MemberIdGenerator
{
    public static string NextMembershipCode(ApplicationDbContext db)
    {
        var count = db.Memberships.Count();
        return $"MEM-{count + 1:D6}";
    }

    public static string NextFamilyCardCode(ApplicationDbContext db)
    {
        var count = db.FamilyMembers.Count();
        return $"FAM-{count + 1:D6}";
    }
}
