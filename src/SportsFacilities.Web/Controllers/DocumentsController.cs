using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

// Documents are sensitive personal records (CNIC, medical). This is the only way to read
// one back — never a direct static-file URL — and it always re-checks ownership server-side.
[Authorize(Policy = AuthPolicies.Customer)]
public class DocumentsController(ApplicationDbContext db, DocumentStorageService storage) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Download(int id)
    {
        var document = await db.Documents
            .Include(d => d.Application)
            .FirstOrDefaultAsync(d => d.Id == id && d.Application!.UserId == CurrentUserId);

        if (document is null)
        {
            return NotFound();
        }

        var fullPath = storage.GetFullPath(document.StoredPath);
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        var stream = System.IO.File.OpenRead(fullPath);
        return File(stream, document.ContentType, document.FileName);
    }
}
