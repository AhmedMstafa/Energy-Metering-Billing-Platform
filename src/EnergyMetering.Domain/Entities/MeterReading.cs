using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;
using EnergyMetering.Domain.Exceptions;
using EnergyMetering.Domain.Services;

namespace EnergyMetering.Domain.Entities;

public sealed class MeterReading : BaseEntity
{
    public MeterReading()
    {
    }

    private MeterReading(
        string id,
        string meterId,
        DateTimeOffset readingTimestamp,
        decimal rawValue,
        decimal deltaKwh,
        bool isRollover,
        bool isNegativeAnomaly,
        TimeBandType timeBand,
        ReadingType readingType,
        string? batchId)
        : base(id)
    {
        MeterId = meterId;
        ReadingTimestamp = readingTimestamp;
        RawValue = rawValue;
        CalculatedDeltaKwh = deltaKwh;
        IsRollover = isRollover;
        IsNegativeAnomaly = isNegativeAnomaly;
        TimeBand = timeBand;
        ReadingType = readingType;
        BatchId = batchId;
    }

    public string MeterId { get; set; } = default!;
    public DateTimeOffset ReadingTimestamp { get; set; }
    public decimal RawValue { get; set; }
    public decimal CalculatedDeltaKwh { get; set; }
    public bool IsRollover { get; set; }
    public bool IsNegativeAnomaly { get; set; }
    public TimeBandType TimeBand { get; set; } = TimeBandType.OffPeak;
    public ReadingType ReadingType { get; set; } = ReadingType.CumulativeKwh;
    public string? BatchId { get; set; }
    public bool IsCorrected { get; set; }

    /// <summary>
    /// Creates a reading and interprets the register delta, including rollover/anomaly detection.
    /// The first reading of a meter always has a zero delta.
    /// </summary>
    public static MeterReading Create(
        Meter meter,
        DateTimeOffset timestamp,
        decimal rawValue,
        TimeBandType timeBand,
        ReadingType readingType = ReadingType.CumulativeKwh,
        string? batchId = null)
    {
        if (rawValue < 0 || rawValue > meter.MaxMeterValue)
        {
            throw new NegativeConsumptionException(
                $"Reading value {rawValue} is outside the meter register range 0..{meter.MaxMeterValue}.");
        }

        if (!meter.HasPreviousReading)
        {
            return new MeterReading(
                IdGenerator.New("rdg"), meter.Id, timestamp, rawValue, 0m, false, false,
                timeBand, readingType, batchId);
        }

        var result = ConsumptionCalculator.Calculate(
            meter.LastReadingValue, rawValue, meter.MaxMeterValue, meter.IsBidirectional);

        return new MeterReading(
            IdGenerator.New("rdg"), meter.Id, timestamp, rawValue,
            result.DeltaKwh, result.IsRollover, result.IsNegativeAnomaly,
            timeBand, readingType, batchId);
    }
}
