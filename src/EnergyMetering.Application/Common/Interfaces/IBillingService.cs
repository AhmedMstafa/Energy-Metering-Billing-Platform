using EnergyMetering.Application.Common.Models;

namespace EnergyMetering.Application.Common.Interfaces;

/// <summary>
/// Idempotent billing run generator.
/// </summary>
public interface IBillingService
{
    Task<BillingRunDto> RunAsync(
        string organizationId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        DateTimeOffset dueDate,
        string requesterId,
        CancellationToken cancellationToken = default);
}
