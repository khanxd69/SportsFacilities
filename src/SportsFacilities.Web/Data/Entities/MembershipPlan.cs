using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §8/§54.5-7/checkpoint §4. RestrictedToCategory is a [REC] interpretation of the
// open Golf-eligibility question (checkpoint §10.1) — the only concrete hint anywhere in the
// docs is "Master students being the current intended eligible category" (§8), so Golf is
// seeded restricted to Master Student and Gymnasium is seeded open (null = all categories).
// A single nullable category is enough for today's actual rule; if eligibility ever needs
// multiple categories at once, this becomes a proper join table then, not before.
public class MembershipPlan
{
    public int Id { get; set; }
    public required MembershipType Type { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public int DurationMonths { get; set; } = 12;
    public required decimal BasePrice { get; set; }
    public CustomerCategory? RestrictedToCategory { get; set; }
    public bool IsActive { get; set; } = true;
}
