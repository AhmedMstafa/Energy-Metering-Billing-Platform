using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class Tariff : BaseEntity, IAggregateRoot
{
    public Tariff()
    {
        TimeBands = new List<TariffTimeBand>();
        Tiers = new List<TariffTier>();
    }

    public Tariff(
        string id,
        string organizationId,
        string tariffCode,
        string name,
        string currency,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo)
        : base(id)
    {
        OrganizationId = organizationId;
        TariffCode = tariffCode;
        Name = name;
        Currency = currency;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsActive = true;
        TimeBands = new List<TariffTimeBand>();
        Tiers = new List<TariffTier>();
    }

    public string OrganizationId { get; set; } = default!;
    public string TariffCode { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Currency { get; set; } = "EGP";
    public DateTimeOffset EffectiveFrom { get; set; }
    public DateTimeOffset? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<TariffTimeBand> TimeBands { get; set; }
    public ICollection<TariffTier> Tiers { get; set; }
}
