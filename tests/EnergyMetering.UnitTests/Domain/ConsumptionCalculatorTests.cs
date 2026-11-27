using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using EnergyMetering.Domain.Exceptions;
using EnergyMetering.Domain.Services;
using FluentAssertions;

namespace EnergyMetering.UnitTests.Domain;

public sealed class ConsumptionCalculatorTests
{
    private const decimal MaxValue = 99_999m;

    [Fact]
    public void Calculate_NormalForwardReading_ReturnsSimpleDelta()
    {
        var result = ConsumptionCalculator.Calculate(10_250.25m, 10_264.75m, MaxValue);

        result.DeltaKwh.Should().Be(14.50m);
        result.IsRollover.Should().BeFalse();
        result.IsNegativeAnomaly.Should().BeFalse();
    }

    [Fact]
    public void Calculate_ValidRollover_UsesRegisterWrapFormula()
    {
        var result = ConsumptionCalculator.Calculate(99_990m, 12.50m, MaxValue);

        result.DeltaKwh.Should().Be(21.50m);
        result.IsRollover.Should().BeTrue();
        result.IsNegativeAnomaly.Should().BeFalse();
    }

    [Fact]
    public void Calculate_UnexpectedDrop_FlagsNegativeAnomaly()
    {
        var result = ConsumptionCalculator.Calculate(50_000m, 12.50m, MaxValue);

        result.DeltaKwh.Should().BeNegative();
        result.IsRollover.Should().BeFalse();
        result.IsNegativeAnomaly.Should().BeTrue();
    }

    [Fact]
    public void Calculate_BidirectionalMeter_AllowsNegativeFeedIn()
    {
        var result = ConsumptionCalculator.Calculate(500m, 450m, MaxValue, isBidirectional: true);

        result.DeltaKwh.Should().Be(-50m);
        result.IsNegativeAnomaly.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Calculate_InvalidMaxValue_ThrowsDomainValidationException(decimal max)
    {
        var act = () => ConsumptionCalculator.Calculate(10m, 20m, max);

        act.Should().Throw<DomainValidationException>()
           .WithMessage("Meter maximum value must be greater than zero.");
    }

    [Fact]
    public void MeterReading_Create_FirstReading_HasZeroDelta()
    {
        var meter = CreateMeter();

        var reading = MeterReading.Create(meter, DateTimeOffset.UtcNow, 100m, TimeBandType.Peak);

        reading.CalculatedDeltaKwh.Should().Be(0m);
        reading.IsRollover.Should().BeFalse();
        reading.IsNegativeAnomaly.Should().BeFalse();
    }

    [Fact]
    public void MeterReading_Create_CrossesRollover_FlagsReading()
    {
        var meter = CreateMeter();
        meter.ApplyReading(99_995m);

        var reading = MeterReading.Create(meter, DateTimeOffset.UtcNow, 5m, TimeBandType.OffPeak);

        reading.CalculatedDeltaKwh.Should().Be(9m);
        reading.IsRollover.Should().BeTrue();
    }

    private static Meter CreateMeter() => new(
        "mtr_test_001", "org_1", "EM-TEST-001", MeterType.SmartSinglePhase,
        5, MaxValue, "cust_1", DateTimeOffset.UtcNow);
}
