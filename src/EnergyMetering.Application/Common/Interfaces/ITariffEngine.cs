using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Application.Common.Interfaces;

/// <summary>
/// Time-of-Use calculation engine: splits consumption across daily band intervals and tiers.
/// </summary>
public interface ITariffEngine
{
    TariffCalculationDto Calculate(
        Tariff tariff,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        decimal totalKwh);

    TimeBandType ResolveBand(Tariff tariff, DateTimeOffset timestamp);
}
