using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnergyMetering.Infrastructure.Services;

public sealed class IdempotencyService(IApplicationDbContext db) : IIdempotencyService
{
    public async Task<IdempotencyRecordDto?> GetAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var record = await db.IdempotencyKeys
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == key && x.ExpiresAt > DateTimeOffset.UtcNow, cancellationToken);

        return record is null || record.StatusCode is null || record.ResponseJson is null
            ? null
            : new IdempotencyRecordDto(record.StatusCode.Value, record.ResponseJson, record.RequestHash);
    }

    public async Task StoreAsync(
        string key,
        string requestPath,
        string requestHash,
        int statusCode,
        string responseJson,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        var record = await db.IdempotencyKeys.FirstOrDefaultAsync(x => x.Id == key, cancellationToken);
        if (record is null)
        {
            db.Add(new IdempotencyKey(key, requestPath, requestHash, expiresAt)
            {
                StatusCode = statusCode,
                ResponseJson = responseJson
            });
        }
        else
        {
            record.StatusCode = statusCode;
            record.ResponseJson = responseJson;
            record.RequestHash = requestHash;
            record.ExpiresAt = expiresAt;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
