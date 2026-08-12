using System.ComponentModel.DataAnnotations;
using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Models.Memberships;

public class AddFamilyMemberViewModel
{
    public int MembershipId { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Relationship is required.")]
    public FamilyRelationship Relationship { get; set; }
}
