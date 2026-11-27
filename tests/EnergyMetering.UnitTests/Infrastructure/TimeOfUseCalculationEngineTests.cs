using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using EnergyMetering.Infrastructure.Services;
using FluentAssertions;

namespace EnergyMetering.UnitTests.Infrastructure;

public sealed class TimeOfUseCalculationEngineTests
{
    private static readonly DateTimeOffset PeriodStart = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodEnd = PeriodStart.AddDays(1);

    private readonly TimeOfUseCalculationEngine _engine = new();

    [Fact]
    public void Calculate_SplitsConsumptionByBandDurationAndAppliesCumulativeTiers()
    {
        var tariff = CreateTariff(
            new TariffTimeBand("b_peak", "tar_test", TimeBandType.Peak, new TimeSpan(8, 0, 0), new TimeSpan(20, 0, 0), 2m),
            new TariffTimeBand("b_off", "tar_test", TimeBandType.OffPeak, new TimeSpan(20, 0, 0), new TimeSpan(8, 0, 0), 1m));
        AddTiers(tariff, 100m);

        var result = _engine.Calculate(tariff, PeriodStart, PeriodEnd, 240m);

        result.TotalKwh.Should().Be(240m);
        result.SubTotal.Should().Be(440m);
        result.Bands.Should().SatisfyRespectively(
            band =>
            {
                band.Band.Should().Be(TimeBandType.Peak);
                band.Kwh.Should().Be(100m);
                band.RatePerKwh.Should().Be(2m);
                band.Cost.Should().Be(200m);
            },
            band =>
            {
                band.Band.Should().Be(TimeBandType.Peak);
                band.Kwh.Should().Be(20m);
                band.RatePerKwh.Should().Be(3m);
                band.Cost.Should().Be(60m);
            },
            band =>
            {
                band.Band.Should().Be(TimeBandType.OffPeak);
                band.Kwh.Should().Be(120m);
                band.RatePerKwh.Should().Be(1.5m);
                band.Cost.Should().Be(180m);
            });
    }

    [Fact]
    public void Calculate_WithoutTiers_LeavesSubTotalAtZero()
    {
        var tariff = CreateTariff(
            new TariffTimeBand("b_peak", "tar_test", TimeBandType.Peak, new TimeSpan(8, 0, 0), new TimeSpan(20, 0, 0), 2m));

        var result = _engine.Calculate(tariff, PeriodStart, PeriodEnd, 100m);

        result.TotalKwh.Should().Be(100m);
        result.SubTotal.Should().Be(0m);
        result.Bands.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_WithoutBands_ReturnsZeroCost()
    {
        var tariff = CreateTariff();
        AddTiers(tariff, null);

        var result = _engine.Calculate(tariff, PeriodStart, PeriodEnd, 75m);

        result.TotalKwh.Should().Be(75m);
        result.SubTotal.Should().Be(0m);
        result.Bands.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_RoundingRedistribution_KeepsBandSumEqualToBilledTotal()
    {
        var tariff = CreateTariff(
            new TariffTimeBand("b_peak", "tar_test", TimeBandType.Peak, TimeSpan.Zero, new TimeSpan(8, 0, 0), 1m),
            new TariffTimeBand("b_shoulder", "tar_test", TimeBandType.Shoulder, new TimeSpan(8, 0, 0), new TimeSpan(16, 0, 0), 1m),
            new TariffTimeBand("b_off", "tar_test", TimeBandType.OffPeak, new TimeSpan(16, 0, 0), new TimeSpan(24, 0, 0), 1m));
        AddTiers(tariff, null);

        var result = _engine.Calculate(tariff, PeriodStart, PeriodEnd, 10.01m);

        result.Bands.Sum(x => x.Kwh).Should().Be(10.01m);
        result.Bands.Sum(x => x.Cost).Should().Be(10.01m);
    }

    [Fact]
    public void Calculate_InvalidInputs_ThrowArgumentExceptions()
    {
        var tariff = CreateTariff(
            new TariffTimeBand("b_peak", "tar_test", TimeBandType.Peak, TimeSpan.Zero, new TimeSpan(24, 0, 0), 1m));

        var equalPeriod = () => _engine.Calculate(tariff, PeriodStart, PeriodStart, 10m);
        var reversedPeriod = () => _engine.Calculate(tariff, PeriodStart, PeriodStart.AddHours(-1), 10m);
        var negativeConsumption = () => _engine.Calculate(tariff, PeriodStart, PeriodEnd, -1m);

        equalPeriod.Should().Throw<ArgumentException>().WithParameterName("periodEnd");
        reversedPeriod.Should().Throw<ArgumentException>().WithParameterName("periodEnd");
        negativeConsumption.Should().Throw<ArgumentException>().WithParameterName("totalKwh");
    }

    [Theory]
    [InlineData(6, TimeBandType.OffPeak)]
    [InlineData(12, TimeBandType.Shoulder)]
    [InlineData(20, TimeBandType.Peak)]
    [InlineData(23, TimeBandType.OffPeak)]
    public void ResolveBand_MidnightCrossingBand_ResolvesExpectedBand(int hour, TimeBandType expected)
    {
        var tariff = CreateTariff(
            new TariffTimeBand("b_shoulder", "tar_test", TimeBandType.Shoulder, new TimeSpan(7, 0, 0), new TimeSpan(18, 0, 0), 1m),
            new TariffTimeBand("b_peak", "tar_test", TimeBandType.Peak, new TimeSpan(18, 0, 0), new TimeSpan(23, 0, 0), 2m),
            new TariffTimeBand("b_off", "tar_test", TimeBandType.OffPeak, new TimeSpan(23, 0, 0), new TimeSpan(7, 0, 0), 0.5m));

        var band = _engine.ResolveBand(tariff, PeriodStart.AddHours(hour));

        band.Should().Be(expected);
    }

    private static Tariff CreateTariff(params TariffTimeBand[] bands)
    {
        var tariff = new Tariff("tar_test", "org_1", "TEST_TOU", "Test TOU", "EGP", PeriodStart, null);
        foreach (var band in bands)
        {
            tariff.TimeBands.Add(band);
        }

        return tariff;
    }

    private static void AddTiers(Tariff tariff, decimal? tierOneMax)
    {
        tariff.Tiers.Add(new TariffTier("tier_1", tariff.Id, 1, tierOneMax, 1m));
        if (tierOneMax is not null)
        {
            tariff.Tiers.Add(new TariffTier("tier_2", tariff.Id, 2, null, 1.5m));
        }
    }
}
