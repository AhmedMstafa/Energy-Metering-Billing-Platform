using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EnergyMetering.Infrastructure.Persistence;

/// <summary>
/// Deterministic baseline data required by the platform on first migration.
/// </summary>
internal static class Seeding
{
    private static readonly DateTimeOffset SeedDate = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static void Apply(ModelBuilder modelBuilder)
    {
        const string residential = "tar_residential_tou";
        const string commercial = "tar_commercial_tou";

        modelBuilder.Entity<Organization>().HasData(new Organization("org_1", "National Energy Utility", "EGP")
        {
            CreatedAt = SeedDate
        });

        modelBuilder.Entity<Tariff>().HasData(
            new Tariff(residential, "org_1", "RESIDENTIAL_TOU", "Residential Time-Of-Use", "EGP", SeedDate, null)
            {
                CreatedAt = SeedDate
            },
            new Tariff(commercial, "org_1", "COMMERCIAL_TOU", "Commercial Time-Of-Use", "EGP", SeedDate, null)
            {
                CreatedAt = SeedDate
            });

        modelBuilder.Entity<TariffTimeBand>().HasData(
            Band("res_peak", residential, TimeBandType.Peak, 18, 23, 2.10m),
            Band("res_shoulder", residential, TimeBandType.Shoulder, 7, 18, 1.35m),
            Band("res_offpeak", residential, TimeBandType.OffPeak, 23, 7, 0.75m),
            Band("com_peak", commercial, TimeBandType.Peak, 18, 23, 2.15m),
            Band("com_shoulder", commercial, TimeBandType.Shoulder, 7, 18, 1.45m),
            Band("com_offpeak", commercial, TimeBandType.OffPeak, 23, 7, 0.85m));

        modelBuilder.Entity<TariffTier>().HasData(
            new TariffTier("tier_res_1", residential, 1, 100m, 1.0000m) { CreatedAt = SeedDate },
            new TariffTier("tier_res_2", residential, 2, null, 1.1500m) { CreatedAt = SeedDate },
            new TariffTier("tier_com_1", commercial, 1, 1000m, 1.0000m) { CreatedAt = SeedDate },
            new TariffTier("tier_com_2", commercial, 2, null, 1.2500m) { CreatedAt = SeedDate });

        modelBuilder.Entity<Meter>().HasData(new Meter(
            "mtr_demo_001", "org_1", "EM-DEMO-001", MeterType.SmartSinglePhase,
            6, 999_999m, "cust_demo_001", SeedDate, residential)
        {
            CreatedAt = SeedDate
        });
    }

    private static TariffTimeBand Band(
        string id,
        string tariffId,
        TimeBandType bandType,
        int startHour,
        int endHour,
        decimal rate) =>
        new(id, tariffId, bandType, new TimeSpan(startHour, 0, 0), new TimeSpan(endHour, 0, 0), rate)
        {
            CreatedAt = SeedDate
        };
}
