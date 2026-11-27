namespace EnergyMetering.Domain.Common;

/// <summary>
/// Shared identity and audit fields for all persisted entities.
/// </summary>
public abstract class BaseEntity
{
    protected BaseEntity()
    {
    }

    protected BaseEntity(string id)
    {
        Id = id;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string Id { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
}
