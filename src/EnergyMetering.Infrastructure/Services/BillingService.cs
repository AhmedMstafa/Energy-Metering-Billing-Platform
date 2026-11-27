using System.Security.Cryptography;
using System.Text;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EnergyMetering.Infrastructure.Services;

/// <summary>
/// Idempotent billing generator. Re-running a completed period returns the original execution.
/// </summary>
public sealed class BillingService(
    IApplicationDbContext db,
    ITariffEngine tariffEngine) : IBillingService
{
    public async Task<BillingRunDto> RunAsync(
        string organizationId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        DateTimeOffset dueDate,
        string requesterId,
        CancellationToken cancellationToken = default)
    {
        if (periodEnd <= periodStart)
        {
            throw new ArgumentException("Billing period end must be after its start.");
        }

        var hash = ComputeHash(organizationId, periodStart, periodEnd);
        var existing = await db.BillingJobExecutions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.IdempotencyHash == hash, cancellationToken);

        if (existing is not null)
        {
            return ToDto(existing);
        }

        var job = new BillingJobExecution(
            IdGenerator.New("job_bill"), organizationId, periodStart, periodEnd, hash, dueDate)
        {
            CreatedBy = requesterId
        };
        db.Add(job);

        var anomalousMeterIds = await db.NegativeConsumptionAnomalies
            .Where(x => x.InvestigationStatus != InvestigationStatus.Dismissed)
            .Select(x => x.MeterId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var anomalousSet = anomalousMeterIds.ToHashSet(StringComparer.Ordinal);
        var meters = await db.Meters
            .Where(x => x.OrganizationId == organizationId &&
                        x.Status == MeterStatus.Active &&
                        !x.IsDeleted)
            .ToListAsync(cancellationToken);

        var defaultTariff = await db.Tariffs
            .Include(x => x.TimeBands)
            .Include(x => x.Tiers)
            .FirstOrDefaultAsync(x => x.OrganizationId == organizationId && x.IsActive, cancellationToken);

        var generated = 0;
        var skipped = 0;
        var total = 0m;

        foreach (var meter in meters)
        {
            if (anomalousSet.Contains(meter.Id))
            {
                skipped++;
                continue;
            }

            var alreadyBilled = await db.Invoices.AnyAsync(
                x => x.MeterId == meter.Id &&
                     x.PeriodStart == periodStart &&
                     x.PeriodEnd == periodEnd,
                cancellationToken);
            if (alreadyBilled)
            {
                skipped++;
                continue;
            }

            var readings = await db.MeterReadings
                .Where(x => x.MeterId == meter.Id &&
                            x.ReadingTimestamp >= periodStart &&
                            x.ReadingTimestamp <= periodEnd &&
                            !x.IsNegativeAnomaly &&
                            !x.IsCorrected)
                .ToListAsync(cancellationToken);

            var billedKwh = readings.Sum(x => x.CalculatedDeltaKwh).Round4();
            if (billedKwh <= 0)
            {
                skipped++;
                continue;
            }

            var tariff = meter.TariffId is null
                ? defaultTariff
                : await db.Tariffs.Include(x => x.TimeBands).Include(x => x.Tiers)
                      .FirstOrDefaultAsync(x => x.Id == meter.TariffId, cancellationToken);
            tariff ??= defaultTariff;
            if (tariff is null)
            {
                skipped++;
                continue;
            }

            var calculation = tariffEngine.Calculate(tariff, periodStart, periodEnd, billedKwh);
            var invoice = new Invoice(
                IdGenerator.New("inv"),
                $"INV-{periodStart:yyyyMM}-{generated + 1:D4}-{Guid.NewGuid():N}"[..32],
                meter.Id,
                meter.CustomerId,
                job.Id,
                periodStart,
                periodEnd,
                dueDate)
            {
                CreatedBy = requesterId,
                Currency = tariff.Currency
            };
            job.Currency = tariff.Currency;

            foreach (var band in calculation.Bands)
            {
                if (band.Kwh <= 0)
                {
                    continue;
                }

                invoice.LineItems.Add(new InvoiceLineItem(
                    IdGenerator.New("li"),
                    invoice.Id,
                    LineItemType.EnergyCharge,
                    band.Band,
                    band.Kwh,
                    band.RatePerKwh,
                    band.Cost)
                {
                    CreatedBy = requesterId
                });
            }

            invoice.RecalculateTotals();
            db.Add(invoice);
            generated++;
            total += invoice.TotalAmount;
        }

        job.InvoicesGenerated = generated;
        job.InvoicesSkippedAlreadyBilled = skipped;
        job.TotalBilledAmount = total.Round4();
        job.Status = BillingJobStatus.Completed;
        job.CompletedAt = DateTimeOffset.UtcNow;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent run may have won the race; return its execution without double billing.
            var winner = await db.BillingJobExecutions.AsNoTracking()
                .FirstOrDefaultAsync(x => x.IdempotencyHash == hash, cancellationToken);
            if (winner is not null)
            {
                return ToDto(winner);
            }

            throw;
        }

        return ToDto(job);
    }

    private static string ComputeHash(string organizationId, DateTimeOffset start, DateTimeOffset end) =>
        Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{organizationId}|{start:O}|{end:O}")));

    private static BillingRunDto ToDto(BillingJobExecution job) => new(
        job.Id,
        job.Status.ToString().ToUpperInvariant(),
        job.InvoicesGenerated,
        job.InvoicesSkippedAlreadyBilled,
        job.TotalBilledAmount,
        job.Currency);
}
