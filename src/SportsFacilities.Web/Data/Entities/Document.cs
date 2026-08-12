using SportsFacilities.Web.Constants;

namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §25/§48. StoredPath points outside wwwroot (App_Data/uploads) — these are
// sensitive personal documents (CNIC, medical records) and must never be reachable by a
// direct static-file URL; downloads go through DocumentsController with an ownership check.
public class Document
{
    public int Id { get; set; }

    public int ApplicationId { get; set; }
    public MembershipApplication? Application { get; set; }

    public required DocumentType Type { get; set; }
    public required string FileName { get; set; }
    public required string StoredPath { get; set; }
    public required string ContentType { get; set; }
    public long FileSizeBytes { get; set; }

    public DocumentVerificationStatus VerificationStatus { get; set; } = DocumentVerificationStatus.Submitted;
    public int? VerifiedByAdminId { get; set; }
    public AdminAccount? VerifiedByAdmin { get; set; }
    public DateTime? VerifiedAt { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
