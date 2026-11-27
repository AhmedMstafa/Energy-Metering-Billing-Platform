using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using EnergyMetering.Infrastructure.Persistence;
using EnergyMetering.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace EnergyMetering.UnitTests.Infrastructure;

public sealed class BillingServiceTests
{
    private static readonly DateTimeOffset PeriodStart = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodEnd = PeriodStart.AddDays(1);
    private static readonly DateTimeOffset DueDate = PeriodEnd.AddDays(14);

    [Fact]
    public async Task RunAsync_GeneratesInvoiceWithLineItemsForMeterWithConsumption()
    {
        await using var db = CreateDatabase();
        var meter = SeedMeterWithTariff(db);
        SeedConsumption(db, meter, 50m);
        var service = new BillingService(db, new TimeOfUseCalculationEngine());

        var result = await service.RunAsync("org_1", PeriodStart, PeriodEnd, DueDate, "billing-admin");

        result.Status.Should().Be("COMPLETED");
        result.InvoicesGenerated.Should().Be(1);
        result.InvoicesSkippedAlreadyBilled.Should().Be(1); // seeded demo meter has no consumption
        result.TotalBilledAmount.Should().Be(57m); // 50 kWh at 1 EGP/kWh + 14% tax
        result.Currency.Should().Be("EGP");

        var invoice = await db.Invoices.SingleAsync(x => x.MeterId == meter.Id);
        invoice.TotalKwh.Should().Be(50m);
        invoice.SubTotalAmount.Should().Be(50m);
        invoice.TaxAmount.Should().Be(7m);
        invoice.LineItems.Should().ContainSingle();
        invoice.LineItems.Single().Kwh.Should().Be(50m);

        var job = await db.BillingJobExecutions.SingleAsync(x => x.Id == result.JobExecutionId);
        job.Status.Should().Be(BillingJobStatus.Completed);
        job.IdempotencyHash.Should().HaveLength(64);
    }

    [Fact]
    public async Task RunAsync_RepeatedForSamePeriod_ReturnsOriginalRunWithoutDoubleBilling()
    {
        await using var db = CreateDatabase();
        var meter = SeedMeterWithTariff(db);
        SeedConsumption(db, meter, 50m);
        var service = new BillingService(db, new TimeOfUseCalculationEngine());

        var first = await service.RunAsync("org_1", PeriodStart, PeriodEnd, DueDate, "billing-admin");
        var second = await service.RunAsync("org_1", PeriodStart, PeriodEnd, DueDate, "billing-admin");

        second.JobExecutionId.Should().Be(first.JobExecutionId);
        second.InvoicesGenerated.Should().Be(first.InvoicesGenerated);
        var job = await db.BillingJobExecutions.SingleAsync(x => x.Id == first.JobExecutionId);
        db.BillingJobExecutions.Count(x => x.IdempotencyHash == job.IdempotencyHash).Should().Be(1);
        db.Invoices.Count(x => x.MeterId == meter.Id).Should().Be(1);
    }

    [Fact]
    public async Task RunAsync_MeterWithOpenNegativeAnomaly_IsSkipped()
    {
        await using var db = CreateDatabase();
        var meter = SeedMeterWithTariff(db);
        SeedConsumption(db, meter, 50m);
        db.NegativeConsumptionAnomalies.Add(new NegativeConsumptionAnomaly(
            "ano_test", meter.Id, "rdg_test", 150m, 100m, 50m, true, true));
        await db.SaveChangesAsync();
        var service = new BillingService(db, new TimeOfUseCalculationEngine());

        var result = await service.RunAsync("org_1", PeriodStart, PeriodEnd, DueDate, "billing-admin");

        result.InvoicesGenerated.Should().Be(0);
        result.InvoicesSkippedAlreadyBilled.Should().Be(2);
        db.Invoices.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_MeterAlreadyInvoicedForPeriod_IsSkipped()
    {
        await using var db = CreateDatabase();
        var meter = SeedMeterWithTariff(db);
        SeedConsumption(db, meter, 50m);
        db.Invoices.Add(new Invoice(
            "inv_existing", "INV-EXISTING", meter.Id, meter.CustomerId, "job_existing",
            PeriodStart, PeriodEnd, DueDate));
        await db.SaveChangesAsync();
        var service = new BillingService(db, new TimeOfUseCalculationEngine());

        var result = await service.RunAsync("org_1", PeriodStart, PeriodEnd, DueDate, "billing-admin");

        result.InvoicesGenerated.Should().Be(0);
        db.Invoices.Should().ContainSingle();
    }

    [Fact]
    public async Task RunAsync_InvalidPeriod_Throws()
    {
        await using var db = CreateDatabase();
        var service = new BillingService(db, new TimeOfUseCalculationEngine());

        var act = () => service.RunAsync("org_1", PeriodEnd, PeriodStart, DueDate, "billing-admin");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private static ApplicationDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"billing_{Guid.NewGuid():N}")
            .Options;
        var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static Meter SeedMeterWithTariff(ApplicationDbContext db)
    {
        var tariff = new Tariff("tar_test", "org_1", "TEST_TOU", "Test TOU", "EGP", PeriodStart, null);
        tariff.TimeBands.Add(new TariffTimeBand(
            "band_all", tariff.Id, TimeBandType.Peak, TimeSpan.Zero, TimeSpan.FromHours(24), 1m));
        tariff.Tiers.Add(new TariffTier("tier_all", tariff.Id, 1, null, 1m));

        var meter = new Meter(
            "mtr_test", "org_1", "EM-TEST-001", MeterType.SmartSinglePhase,
            6, 999_999m, "cust_1", PeriodStart.AddDays(-30), tariff.Id);

        db.AddRange(tariff, meter);
        db.SaveChanges();
        return meter;
    }

    private static void SeedConsumption(ApplicationDbContext db, Meter meter, decimal deltaKwh)
    {
        db.MeterReadings.Add(new MeterReading
        {
            Id = IdGenerator.New("rdg"),
            MeterId = meter.Id,
            ReadingTimestamp = PeriodStart.AddHours(1),
            RawValue = 100m,
            CalculatedDeltaKwh = 0m,
            TimeBand = TimeBandType.Peak
        });
        db.MeterReadings.Add(new MeterReading
        {
            Id = IdGenerator.New("rdg"),
            MeterId = meter.Id,
            ReadingTimestamp = PeriodStart.AddHours(2),
            RawValue = 100m + deltaKwh,
            CalculatedDeltaKwh = deltaKwh,
            TimeBand = TimeBandType.Peak
        });
        db.SaveChanges();
    }
}
