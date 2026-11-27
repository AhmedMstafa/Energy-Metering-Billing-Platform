using EnergyMetering.Domain.Exceptions;

namespace EnergyMetering.Domain.Services;

/// <summary>
/// Result of interpreting a cumulative meter register reading.
/// </summary>
public sealed record ConsumptionResult(
    decimal DeltaKwh,
    bool IsRollover,
    bool IsNegativeAnomaly,
    string? Reason);

/// <summary>
/// Pure domain algorithm for rollover detection and negative consumption validation.
/// </summary>
public static class ConsumptionCalculator
{
    public const decimal RolloverProximityThreshold = 0.90m;
    public const decimal PostRolloverThreshold = 0.10m;

    public static ConsumptionResult Calculate(
        decimal previousValue,
        decimal currentValue,
        decimal maxMeterValue,
        bool isBidirectional = false)
    {
        if (maxMeterValue <= 0)
        {
            throw new DomainValidationException("Meter maximum value must be greater than zero.");
        }

        if (previousValue < 0 || currentValue < 0)
        {
            throw new NegativeConsumptionException("Meter register values cannot be negative.");
        }

        if (currentValue >= previousValue)
        {
            return new ConsumptionResult(currentValue - previousValue, false, false, null);
        }

        // Solar/bidirectional meters legitimately report reverse (negative) energy.
        if (isBidirectional)
        {
            return new ConsumptionResult(currentValue - previousValue, false, false, "Bidirectional feed-in");
        }

        var rolloverDelta = (maxMeterValue - previousValue) + currentValue;
        var looksLikeRollover =
            previousValue <= maxMeterValue &&
            currentValue <= maxMeterValue * PostRolloverThreshold &&
            previousValue >= maxMeterValue * RolloverProximityThreshold &&
            rolloverDelta >= 0;

        if (looksLikeRollover)
        {
            return new ConsumptionResult(rolloverDelta, true, false, "Meter register rollover detected");
        }

        return new ConsumptionResult(
            currentValue - previousValue,
            false,
            true,
            "Reading dropped without a valid rollover; negative consumption anomaly");
    }
}
