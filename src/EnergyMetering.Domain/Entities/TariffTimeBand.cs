using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class TariffTimeBand : BaseEntity
{
    public TariffTimeBand()
    {
    }

    public TariffTimeBand(
        string id,
        string tariffId,
        TimeBandType bandType,
        TimeSpan startTime,
        TimeSpan endTime,
        decimal ratePerKwh)
        : base(id)
    {
        TariffId = tariffId;
        BandType = bandType;
        StartTime = startTime;
        EndTime = endTime;
        RatePerKwh = ratePerKwh;
    }

    public string TariffId { get; set; } = default!;
    public TimeBandType BandType { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public decimal RatePerKwh { get; set; }
}
