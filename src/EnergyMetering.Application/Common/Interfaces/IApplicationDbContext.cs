using EnergyMetering.Domain.Entities;

namespace EnergyMetering.Application.Common.Interfaces;

/// <summary>
/// Persistence abstraction exposed to Application handlers without leaking EF Core.
/// </summary>
public interface IApplicationDbContext
{
    IQueryable<Organization> Organizations { get; }
    IQueryable<Meter> Meters { get; }
    IQueryable<MeterReading> MeterReadings { get; }
    IQueryable<ReadingCorrection> ReadingCorrections { get; }
    IQueryable<NegativeConsumptionAnomaly> NegativeConsumptionAnomalies { get; }
    IQueryable<MeterCalibration> MeterCalibrations { get; }
    IQueryable<Tariff> Tariffs { get; }
    IQueryable<TariffTimeBand> TariffTimeBands { get; }
    IQueryable<TariffTier> TariffTiers { get; }
    IQueryable<TariffSimulation> TariffSimulations { get; }
    IQueryable<BillingJobExecution> BillingJobExecutions { get; }
    IQueryable<Invoice> Invoices { get; }
    IQueryable<InvoiceLineItem> InvoiceLineItems { get; }
    IQueryable<BankStatement> BankStatements { get; }
    IQueryable<BankTransaction> BankTransactions { get; }
    IQueryable<PaymentReconciliation> PaymentReconciliations { get; }
    IQueryable<WebhookSubscription> WebhookSubscriptions { get; }
    IQueryable<AuditLog> AuditLogs { get; }
    IQueryable<IdempotencyKey> IdempotencyKeys { get; }

    Task<Tariff?> GetTariffWithDetailsAsync(string tariffId, CancellationToken cancellationToken = default);

    void Add<TEntity>(TEntity entity) where TEntity : class;
    void Remove<TEntity>(TEntity entity) where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
