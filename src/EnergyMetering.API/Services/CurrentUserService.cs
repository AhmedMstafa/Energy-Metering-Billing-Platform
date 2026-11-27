using EnergyMetering.Application.Common.Interfaces;

namespace EnergyMetering.API.Services;

/// <summary>
/// Reads ambient request context populated by API middleware.
/// </summary>
public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public string? UserId =>
        accessor.HttpContext?.Items["RequesterId"] as string ??
        accessor.HttpContext?.User.FindFirst("sub")?.Value;

    public string? OrganizationId => accessor.HttpContext?.Items["OrganizationId"] as string;

    public string CorrelationId =>
        accessor.HttpContext?.Items["CorrelationId"] as string ?? "unknown";
}
