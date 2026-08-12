using System.ComponentModel.DataAnnotations;

namespace SportsFacilities.Web.Models.Memberships;

// Dev-Docs §25 lists CNIC copy and medical documentation as the baseline required documents;
// "other required forms" is covered by the optional third file.
public class ApplyViewModel
{
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;

    [Required(ErrorMessage = "A CNIC copy is required.")]
    public IFormFile? CnicFile { get; set; }

    [Required(ErrorMessage = "Medical documentation is required.")]
    public IFormFile? MedicalFile { get; set; }

    public IFormFile? OtherFile { get; set; }
}
