using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Infrastructure.Services;

/// <summary>
/// Splits a billing interval into daily time-band slices, then applies consumption tiers.
/// </summary>
public sealed class TimeOfUseCalculationEngine : ITariffEngine
{
    public TariffCalculationDto Calculate(
        Tariff tariff,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        decimal totalKwh)
    {
        if (periodEnd <= periodStart)
        {
            throw new ArgumentException("Period end must be after period start.", nameof(periodEnd));
        }

        if (totalKwh < 0)
        {
            throw new ArgumentException("Total consumption cannot be negative.", nameof(totalKwh));
        }

        if (tariff.TimeBands.Count == 0)
        {
            return new TariffCalculationDto(totalKwh.Round4(), 0m, Array.Empty<BandCostDto>());
        }

        var segments = BuildSegments(tariff, periodStart, periodEnd);
        var totalDuration = segments.Sum(x => (x.End - x.Start).TotalHours);
        if (totalDuration <= 0)
        {
            return new TariffCalculationDto(totalKwh.Round4(), 0m, Array.Empty<BandCostDto>());
        }

        var kwhByBand = segments
            .GroupBy(x => x.Band)
            .ToDictionary(
                x => x.Key,
                x => (totalKwh * (decimal)(x.Sum(s => (s.End - s.Start).TotalHours) / totalDuration)).Round4());

        // Rounding redistribution: keep the sum of band kWh equal to the billed total.
        var difference = totalKwh.Round4() - kwhByBand.Values.Sum();
        if (difference != 0 && kwhByBand.Count > 0)
        {
            var firstBand = kwhByBand.Keys.First();
            kwhByBand[firstBand] = (kwhByBand[firstBand] + difference).Round4();
        }

        var bands = tariff.TimeBands
            .OrderBy(x => x.BandType)
            .ToList();
        var tiers = tariff.Tiers
            .OrderBy(x => x.TierNumber)
            .ToList();

        var results = new List<BandCostDto>();
        var cumulativeKwh = 0m;

        foreach (var band in bands)
        {
            if (!kwhByBand.TryGetValue(band.BandType, out var bandKwh) || bandKwh <= 0)
            {
                continue;
            }

            var remaining = bandKwh;
            foreach (var tier in tiers)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var capacity = tier.MaxKwh is null
                    ? decimal.MaxValue
                    : Math.Max(0m, tier.MaxKwh.Value - cumulativeKwh);
                var chunk = Math.Min(remaining, capacity);
                if (chunk <= 0)
                {
                    continue;
                }

                var rate = (band.RatePerKwh * tier.RateMultiplier).Round4();
                results.Add(new BandCostDto(band.BandType, chunk.Round4(), rate, (chunk * rate).Round4()));
                cumulativeKwh += chunk;
                remaining -= chunk;
            }
        }

        var subTotal = results.Sum(x => x.Cost).Round4();
        return new TariffCalculationDto(totalKwh.Round4(), subTotal, results);
    }

    public TimeBandType ResolveBand(Tariff tariff, DateTimeOffset timestamp)
    {
        foreach (var band in tariff.TimeBands)
        {
            var start = band.StartTime;
            var end = band.EndTime <= start ? band.EndTime.Add(TimeSpan.FromDays(1)) : band.EndTime;
            var timeOfDay = timestamp.TimeOfDay;

            if (timeOfDay >= start && timeOfDay < end)
            {
                return band.BandType;
            }

            if (end > TimeSpan.FromDays(1) && timeOfDay < end - TimeSpan.FromDays(1))
            {
                return band.BandType;
            }
        }

        return TimeBandType.OffPeak;
    }

    private static List<(DateTimeOffset Start, DateTimeOffset End, TimeBandType Band)> BuildSegments(
        Tariff tariff,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd)
    {
        var segments = new List<(DateTimeOffset, DateTimeOffset, TimeBandType)>();

        // Begin one day early so bands that wrap midnight (e.g. 20:00-08:00) still
        // contribute their overnight slice when the period starts mid-band.
        var day = new DateTimeOffset(periodStart.Year, periodStart.Month, periodStart.Day, 0, 0, 0, periodStart.Offset)
            .AddDays(-1);

        while (day < periodEnd)
        {
            foreach (var band in tariff.TimeBands)
            {
                var start = day.Add(band.StartTime);
                var end = band.EndTime <= band.StartTime
                    ? day.Add(band.EndTime).AddDays(1)
                    : day.Add(band.EndTime);

                var overlapStart = start > periodStart ? start : periodStart;
                var overlapEnd = end < periodEnd ? end : periodEnd;

                if (overlapEnd > overlapStart)
                {
                    segments.Add((overlapStart, overlapEnd, band.BandType));
                }
            }

            day = day.AddDays(1);
        }

        return segments;
    }
}
