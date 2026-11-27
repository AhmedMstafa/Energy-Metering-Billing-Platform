using EnergyMetering.Application.Common.Models;

namespace EnergyMetering.Application.Common.Interfaces;

public interface IIdempotencyService
{
    Task<IdempotencyRecordDto?> GetAsync(string key, CancellationToken cancellationToken = default);

    Task StoreAsync(
        string key,
        string requestPath,
        string requestHash,
        int statusCode,
        string responseJson,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
