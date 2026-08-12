namespace SportsFacilities.Web.Data.Entities;

// Dev-Docs §43/§44/§54.29 — "every sensitive administrative action should have an audit
// trail," and audit records themselves are protected from deletion/modification. Actor
// name/role are snapshotted (not just an FK) so the record stays readable on its own even
// though accounts are never hard-deleted anyway — matches the zero-trust/immutability
// principle the audit trail itself exists to serve.
public class AuditLog
{
    public int Id { get; set; }

    public required string ActorType { get; set; }
    public required int ActorId { get; set; }
    public required string ActorName { get; set; }
    public required string ActorRole { get; set; }

    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public required int EntityId { get; set; }

    public string? PreviousState { get; set; }
    public string? NewState { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
