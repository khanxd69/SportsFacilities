namespace SportsFacilities.Web.Services;

// Saves membership application documents (CNIC, medical records, ...) outside wwwroot so
// they're never reachable by a direct static-file URL — DocumentsController is the only way
// to read one back, and it checks the requester owns the application first.
public class DocumentStorageService(IWebHostEnvironment environment)
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private string UploadsRoot => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    public bool IsAllowed(IFormFile file) =>
        file.Length > 0
        && file.Length <= MaxFileSizeBytes
        && AllowedExtensions.Contains(Path.GetExtension(file.FileName));

    public async Task<string> SaveAsync(int applicationId, IFormFile file)
    {
        var applicationFolder = Path.Combine(UploadsRoot, applicationId.ToString());
        Directory.CreateDirectory(applicationFolder);

        var storedFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var fullPath = Path.Combine(applicationFolder, storedFileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream);

        // Stored relative to UploadsRoot so the root itself can move without invalidating data.
        return Path.Combine(applicationId.ToString(), storedFileName);
    }

    public string GetFullPath(string storedPath) => Path.Combine(UploadsRoot, storedPath);
}
