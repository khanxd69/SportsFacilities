using System.Security.Claims;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Services;

// Dev-Docs §43/§44. Records are append-only by convention — nothing in this codebase ever
// updates or deletes an AuditLog row (matches "audit records are protected from deletion
// and modification," §44).
public class AuditService(ApplicationDbContext db)
{
    public async Task LogAsync(
        ClaimsPrincipal actor, string action, string entityType, int entityId,
        string? previousState = null, string? newState = null)
    {
        var actorId = int.Parse(actor.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var actorName = actor.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        var actorType = actor.HasClaim("AccountType", "Admin") ? "Admin" : "Customer";
        var actorRole = actor.FindFirstValue(ClaimTypes.Role) ?? "Customer";

        db.AuditLogs.Add(new AuditLog
        {
            ActorType = actorType,
            ActorId = actorId,
            ActorName = actorName,
            ActorRole = actorRole,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            PreviousState = previousState,
            NewState = newState
        });
        await db.SaveChangesAsync();
    }
}
