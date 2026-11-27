using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Application.Features.Tariffs;

public sealed record TimeBandRequest(TimeBandType BandName, TimeSpan StartTime, TimeSpan EndTime, decimal RatePerKwh);

public sealed record TierRequest(int TierNumber, decimal? MaxKwh, decimal Multiplier);

public sealed record CreateTariffRequest(
    string TariffCode,
    string Name,
    string Currency,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    IReadOnlyList<TimeBandRequest> TimeBands,
    IReadOnlyList<TierRequest> Tiers);

public sealed record CreateTariffResult(string TariffId, string Status, DateTimeOffset CreatedDate);

public sealed record SimulateTariffRequest(
    string MeterId,
    string TargetTariffId,
    DateTimeOffset SimulationPeriodStart,
    DateTimeOffset SimulationPeriodEnd);

public sealed record BandBreakdownDto(decimal Kwh, decimal Cost);

public sealed record SimulationResult(
    decimal CurrentTotalCost,
    decimal SimulatedTotalCost,
    decimal CostDifference,
    IReadOnlyDictionary<string, BandBreakdownDto> BreakdownByTimeBand);

public sealed record ManageTariffSimulationsRequest(
    string ProposedTariffId,
    string CustomerSegment,
    IReadOnlyList<string> SampleMeterIds,
    int AnalysisWindowMonths);

public sealed record BatchSimulationResult(
    string BatchSimulationId,
    int MetersAnalyzed,
    decimal AggregateProjectedRevenueChangePercent,
    string SummaryUrl);
