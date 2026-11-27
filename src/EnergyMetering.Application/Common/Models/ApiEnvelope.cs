namespace EnergyMetering.Application.Common.Models;

/// <summary>
/// Standard request envelope documented in docs/api-routes.md.
/// </summary>
public sealed record ApiEnvelope<TData>(
    string OrganizationId,
    string RequesterId,
    DateTimeOffset Timestamp,
    TData Data);

/// <summary>
/// Standard response envelope documented in docs/api-routes.md.
/// </summary>
public sealed record ApiResponse<TDetails>(
    string Id,
    string Status,
    DateTimeOffset ProcessedAt,
    TDetails Details)
{
    public static ApiResponse<TDetails> Success(string id, TDetails details) =>
        new(id, "SUCCESS", DateTimeOffset.UtcNow, details);
}
