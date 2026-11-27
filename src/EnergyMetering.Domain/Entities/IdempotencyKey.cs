using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

/// <summary>
/// Database-backed record of an Idempotency-Key replay response.
/// </summary>
public sealed class IdempotencyKey : BaseEntity
{
    public IdempotencyKey()
    {
    }

    public IdempotencyKey(string key, string requestPath, string requestHash, DateTimeOffset expiresAt)
        : base(key)
    {
        Key = key;
        RequestPath = requestPath;
        RequestHash = requestHash;
        ExpiresAt = expiresAt;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string Key { get; set; } = default!;
    public string RequestPath { get; set; } = default!;
    public string RequestHash { get; set; } = default!;
    public string? ResponseJson { get; set; }
    public int? StatusCode { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
