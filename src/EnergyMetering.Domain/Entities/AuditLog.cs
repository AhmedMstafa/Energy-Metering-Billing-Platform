using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class AuditLog : BaseEntity
{
    public AuditLog()
    {
    }

    public AuditLog(
        string id,
        string organizationId,
        string entityName,
        string entityId,
        string action,
        string actorId,
        string changesJson,
        string? summary = null)
        : base(id)
    {
        OrganizationId = organizationId;
        EntityName = entityName;
        EntityId = entityId;
        Action = action;
        ActorId = actorId;
        ChangesJson = changesJson;
        Summary = summary;
        Timestamp = DateTimeOffset.UtcNow;
    }

    public string OrganizationId { get; set; } = default!;
    public string EntityName { get; set; } = default!;
    public string EntityId { get; set; } = default!;
    public string Action { get; set; } = default!;
    public string ActorId { get; set; } = default!;
    public string ChangesJson { get; set; } = "{}";
    public string? Summary { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}
