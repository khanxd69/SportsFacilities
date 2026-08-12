using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §24/§48. ReviewNote isn't in the checkpoint's original field list but is added
// here because a RequiresCorrection/Rejected status is meaningless to the applicant without
// a reason — a genuine usability gap, not scope creep. ReviewedByAdminId/ReviewedAt stay
// null until Phase 12 builds the actual Chief/Head of Sports review action.
public class MembershipApplication
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int PlanId { get; set; }
    public MembershipPlan? Plan { get; set; }

    public MembershipApplicationStatus Status { get; set; } = MembershipApplicationStatus.Submitted;
    public string? ReviewNote { get; set; }

    public int? ReviewedByAdminId { get; set; }
    public AdminAccount? ReviewedByAdmin { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public List<Document> Documents { get; set; } = [];
}
