namespace EnergyMetering.Application.Common.Interfaces;

/// <summary>
/// Ambient request context populated by API middleware and consumed by Application/Infrastructure.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    string? OrganizationId { get; }
    string CorrelationId { get; }
}
