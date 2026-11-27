using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class TariffTier : BaseEntity
{
    public TariffTier()
    {
    }

    public TariffTier(string id, string tariffId, int tierNumber, decimal? maxKwh, decimal rateMultiplier)
        : base(id)
    {
        TariffId = tariffId;
        TierNumber = tierNumber;
        MaxKwh = maxKwh;
        RateMultiplier = rateMultiplier;
    }

    public string TariffId { get; set; } = default!;
    public int TierNumber { get; set; }
    public decimal? MaxKwh { get; set; }
    public decimal RateMultiplier { get; set; } = 1.0000m;
}
