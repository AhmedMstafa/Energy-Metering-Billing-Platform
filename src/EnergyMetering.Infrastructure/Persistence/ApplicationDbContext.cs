using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EnergyMetering.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Meter> Meters => Set<Meter>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();
    public DbSet<ReadingCorrection> ReadingCorrections => Set<ReadingCorrection>();
    public DbSet<NegativeConsumptionAnomaly> NegativeConsumptionAnomalies => Set<NegativeConsumptionAnomaly>();
    public DbSet<MeterCalibration> MeterCalibrations => Set<MeterCalibration>();
    public DbSet<Tariff> Tariffs => Set<Tariff>();
    public DbSet<TariffTimeBand> TariffTimeBands => Set<TariffTimeBand>();
    public DbSet<TariffTier> TariffTiers => Set<TariffTier>();
    public DbSet<TariffSimulation> TariffSimulations => Set<TariffSimulation>();
    public DbSet<BillingJobExecution> BillingJobExecutions => Set<BillingJobExecution>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLineItem> InvoiceLineItems => Set<InvoiceLineItem>();
    public DbSet<BankStatement> BankStatements => Set<BankStatement>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
    public DbSet<PaymentReconciliation> PaymentReconciliations => Set<PaymentReconciliation>();
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

    IQueryable<Organization> IApplicationDbContext.Organizations => Organizations;
    IQueryable<Meter> IApplicationDbContext.Meters => Meters;
    IQueryable<MeterReading> IApplicationDbContext.MeterReadings => MeterReadings;
    IQueryable<ReadingCorrection> IApplicationDbContext.ReadingCorrections => ReadingCorrections;
    IQueryable<NegativeConsumptionAnomaly> IApplicationDbContext.NegativeConsumptionAnomalies => NegativeConsumptionAnomalies;
    IQueryable<MeterCalibration> IApplicationDbContext.MeterCalibrations => MeterCalibrations;
    IQueryable<Tariff> IApplicationDbContext.Tariffs => Tariffs;
    IQueryable<TariffTimeBand> IApplicationDbContext.TariffTimeBands => TariffTimeBands;
    IQueryable<TariffTier> IApplicationDbContext.TariffTiers => TariffTiers;
    IQueryable<TariffSimulation> IApplicationDbContext.TariffSimulations => TariffSimulations;
    IQueryable<BillingJobExecution> IApplicationDbContext.BillingJobExecutions => BillingJobExecutions;
    IQueryable<Invoice> IApplicationDbContext.Invoices => Invoices;
    IQueryable<InvoiceLineItem> IApplicationDbContext.InvoiceLineItems => InvoiceLineItems;
    IQueryable<BankStatement> IApplicationDbContext.BankStatements => BankStatements;
    IQueryable<BankTransaction> IApplicationDbContext.BankTransactions => BankTransactions;
    IQueryable<PaymentReconciliation> IApplicationDbContext.PaymentReconciliations => PaymentReconciliations;
    IQueryable<WebhookSubscription> IApplicationDbContext.WebhookSubscriptions => WebhookSubscriptions;
    IQueryable<AuditLog> IApplicationDbContext.AuditLogs => AuditLogs;
    IQueryable<IdempotencyKey> IApplicationDbContext.IdempotencyKeys => IdempotencyKeys;

    public async Task<Tariff?> GetTariffWithDetailsAsync(string tariffId, CancellationToken cancellationToken = default) =>
        await Tariffs
            .Include(x => x.TimeBands)
            .Include(x => x.Tiers)
            .FirstOrDefaultAsync(x => x.Id == tariffId, cancellationToken);

    void IApplicationDbContext.Add<TEntity>(TEntity entity) => Set<TEntity>().Add(entity);
    void IApplicationDbContext.Remove<TEntity>(TEntity entity) => Set<TEntity>().Remove(entity);

    public async Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new EfTransaction(transaction);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Uniform precision and enum storage as mandated by docs/db-schema.md.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(decimal))
                {
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
                else if (property.ClrType.IsEnum)
                {
                    var converterType = typeof(EnumToStringConverter<>).MakeGenericType(property.ClrType);
                    property.SetValueConverter((ValueConverter)Activator.CreateInstance(converterType)!);
                }
            }
        }

        Seeding.Apply(modelBuilder);
    }
}

internal sealed class EfTransaction(IDbContextTransaction transaction) : ITransaction
{
    public Task CommitAsync(CancellationToken cancellationToken = default) => transaction.CommitAsync(cancellationToken);
    public Task RollbackAsync(CancellationToken cancellationToken = default) => transaction.RollbackAsync(cancellationToken);
    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
