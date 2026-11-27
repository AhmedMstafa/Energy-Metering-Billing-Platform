using EnergyMetering.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyMetering.Infrastructure.Persistence.Configurations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
    }
}

internal sealed class MeterConfiguration : IEntityTypeConfiguration<Meter>
{
    public void Configure(EntityTypeBuilder<Meter> builder)
    {
        builder.ToTable("Meters");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.SerialNumber).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.SerialNumber).IsUnique();
        builder.Property(x => x.CustomerId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.TariffId).HasMaxLength(50);
        builder.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tariff>().WithMany().HasForeignKey(x => x.TariffId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.OrganizationId);
    }
}

internal sealed class MeterReadingConfiguration : IEntityTypeConfiguration<MeterReading>
{
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.ToTable("MeterReadings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.MeterId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.BatchId).HasMaxLength(50);
        builder.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.MeterId, x.ReadingTimestamp });
    }
}

internal sealed class ReadingCorrectionConfiguration : IEntityTypeConfiguration<ReadingCorrection>
{
    public void Configure(EntityTypeBuilder<ReadingCorrection> builder)
    {
        builder.ToTable("ReadingCorrections");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.ReadingId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ReasonCode).HasMaxLength(50).IsRequired();
        builder.HasOne<MeterReading>().WithMany().HasForeignKey(x => x.ReadingId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NegativeConsumptionAnomalyConfiguration : IEntityTypeConfiguration<NegativeConsumptionAnomaly>
{
    public void Configure(EntityTypeBuilder<NegativeConsumptionAnomaly> builder)
    {
        builder.ToTable("NegativeConsumptionAnomalies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.MeterId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ReadingId).HasMaxLength(50).IsRequired();
        builder.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MeterReading>().WithMany().HasForeignKey(x => x.ReadingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.MeterId);
    }
}

internal sealed class MeterCalibrationConfiguration : IEntityTypeConfiguration<MeterCalibration>
{
    public void Configure(EntityTypeBuilder<MeterCalibration> builder)
    {
        builder.ToTable("MeterCalibrations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.MeterId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.CertificateNumber).HasMaxLength(100).IsRequired();
        builder.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TariffConfiguration : IEntityTypeConfiguration<Tariff>
{
    public void Configure(EntityTypeBuilder<Tariff> builder)
    {
        builder.ToTable("Tariffs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.TariffCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.TariffCode).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TariffTimeBandConfiguration : IEntityTypeConfiguration<TariffTimeBand>
{
    public void Configure(EntityTypeBuilder<TariffTimeBand> builder)
    {
        builder.ToTable("TariffTimeBands");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.TariffId).HasMaxLength(50).IsRequired();
        builder.HasOne<Tariff>().WithMany(x => x.TimeBands).HasForeignKey(x => x.TariffId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TariffTierConfiguration : IEntityTypeConfiguration<TariffTier>
{
    public void Configure(EntityTypeBuilder<TariffTier> builder)
    {
        builder.ToTable("TariffTiers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.TariffId).HasMaxLength(50).IsRequired();
        builder.HasOne<Tariff>().WithMany(x => x.Tiers).HasForeignKey(x => x.TariffId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TariffSimulationConfiguration : IEntityTypeConfiguration<TariffSimulation>
{
    public void Configure(EntityTypeBuilder<TariffSimulation> builder)
    {
        builder.ToTable("TariffSimulations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.MeterId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.TariffId).HasMaxLength(50).IsRequired();
        builder.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tariff>().WithMany().HasForeignKey(x => x.TariffId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BillingJobExecutionConfiguration : IEntityTypeConfiguration<BillingJobExecution>
{
    public void Configure(EntityTypeBuilder<BillingJobExecution> builder)
    {
        builder.ToTable("BillingJobExecutions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.IdempotencyHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.IdempotencyHash).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.BillingPeriodStart, x.BillingPeriodEnd }).IsUnique();
        builder.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.InvoiceNumber).IsUnique();
        builder.Property(x => x.MeterId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.CustomerId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.BillingJobId).HasMaxLength(50);
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        // Guarantees no double billing for a meter in the same period.
        builder.HasIndex(x => new { x.MeterId, x.PeriodStart, x.PeriodEnd }).IsUnique();
        builder.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BillingJobExecution>().WithMany().HasForeignKey(x => x.BillingJobId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InvoiceLineItemConfiguration : IEntityTypeConfiguration<InvoiceLineItem>
{
    public void Configure(EntityTypeBuilder<InvoiceLineItem> builder)
    {
        builder.ToTable("InvoiceLineItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.InvoiceId).HasMaxLength(50).IsRequired();
        builder.HasOne<Invoice>().WithMany(x => x.LineItems).HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BankStatementConfiguration : IEntityTypeConfiguration<BankStatement>
{
    public void Configure(EntityTypeBuilder<BankStatement> builder)
    {
        builder.ToTable("BankStatements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.StatementReference).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BankName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BankTransactionConfiguration : IEntityTypeConfiguration<BankTransaction>
{
    public void Configure(EntityTypeBuilder<BankTransaction> builder)
    {
        builder.ToTable("BankTransactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.StatementId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.TransactionReference).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.TransactionReference).IsUnique();
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.HasOne<BankStatement>().WithMany(x => x.Transactions).HasForeignKey(x => x.StatementId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PaymentReconciliationConfiguration : IEntityTypeConfiguration<PaymentReconciliation>
{
    public void Configure(EntityTypeBuilder<PaymentReconciliation> builder)
    {
        builder.ToTable("PaymentReconciliations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.BankTransactionId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.InvoiceId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.MatchedBy).HasMaxLength(50).IsRequired();
        builder.HasOne<BankTransaction>().WithMany().HasForeignKey(x => x.BankTransactionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class WebhookSubscriptionConfiguration : IEntityTypeConfiguration<WebhookSubscription>
{
    public void Configure(EntityTypeBuilder<WebhookSubscription> builder)
    {
        builder.ToTable("WebhookSubscriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.TargetUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.SecretHash).HasMaxLength(64).IsRequired();
        builder.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(50);
        builder.Property(x => x.OrganizationId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ActorId).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.EntityName, x.EntityId });
    }
}

internal sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        builder.ToTable("IdempotencyKeys");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasMaxLength(128);
        builder.Property(x => x.RequestPath).HasMaxLength(256).IsRequired();
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.ExpiresAt);
    }
}
