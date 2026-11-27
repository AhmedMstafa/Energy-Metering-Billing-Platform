using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Tariffs;

public sealed record ManageTariffSimulationsCommand(
    string OrganizationId,
    string RequesterId,
    ManageTariffSimulationsRequest Data) : ICommand<ApiResponse<BatchSimulationResult>>;

public sealed class ManageTariffSimulationsValidator : AbstractValidator<ManageTariffSimulationsCommand>
{
    public ManageTariffSimulationsValidator()
    {
        RuleFor(x => x.Data.ProposedTariffId).NotEmpty();
        RuleFor(x => x.Data.SampleMeterIds).NotEmpty();
        RuleFor(x => x.Data.AnalysisWindowMonths).InclusiveBetween(1, 36);
    }
}

public sealed class ManageTariffSimulationsHandler(IApplicationDbContext db, ITariffEngine engine)
    : IRequestHandler<ManageTariffSimulationsCommand, ApiResponse<BatchSimulationResult>>
{
    public async Task<ApiResponse<BatchSimulationResult>> Handle(
        ManageTariffSimulationsCommand request,
        CancellationToken cancellationToken)
    {
        var proposed = await db.GetTariffWithDetailsAsync(request.Data.ProposedTariffId, cancellationToken);
        if (proposed is null || proposed.OrganizationId != request.OrganizationId)
        {
            throw new NotFoundException("Tariff", request.Data.ProposedTariffId);
        }

        var batchId = IdGenerator.New("sim_batch");
        var periodEnd = DateTimeOffset.UtcNow;
        var periodStart = periodEnd.AddMonths(-request.Data.AnalysisWindowMonths);
        var currentTotal = 0m;
        var projectedTotal = 0m;
        var analyzed = 0;

        foreach (var meterId in request.Data.SampleMeterIds.Distinct())
        {
            var meter = db.Meters.FirstOrDefault(
                x => x.Id == meterId && x.OrganizationId == request.OrganizationId);
            if (meter is null)
            {
                continue;
            }

            var kwh = (db.MeterReadings
                    .Where(x => x.MeterId == meter.Id &&
                                x.ReadingTimestamp >= periodStart &&
                                x.ReadingTimestamp <= periodEnd &&
                                !x.IsNegativeAnomaly &&
                                !x.IsCorrected)
                    .ToList())
                .Sum(x => x.CalculatedDeltaKwh)
                .Round4();

            var projected = engine.Calculate(proposed, periodStart, periodEnd, kwh).SubTotal;
            var current = meter.TariffId is null
                ? 0m
                : await CostForTariffAsync(meter.TariffId, periodStart, periodEnd, kwh, cancellationToken);

            currentTotal += current;
            projectedTotal += projected;
            analyzed++;

            db.Add(new TariffSimulation(
                IdGenerator.New("sim"),
                request.OrganizationId,
                meter.Id,
                proposed.Id,
                periodStart,
                periodEnd)
            {
                CurrentTotalCost = current,
                SimulatedTotalCost = projected,
                CostDifference = (projected - current).Round4(),
                BreakdownJson = "{}",
                BatchId = batchId,
                CreatedBy = request.RequesterId
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        var changePercent = currentTotal == 0
            ? 0m
            : decimal.Round((projectedTotal - currentTotal) / currentTotal * 100m, 4, MidpointRounding.ToEven);

        var result = new BatchSimulationResult(batchId, analyzed, changePercent, $"/simulations/{batchId}.json");
        return ApiResponse<BatchSimulationResult>.Success(batchId, result);
    }

    private async Task<decimal> CostForTariffAsync(
        string tariffId,
        DateTimeOffset start,
        DateTimeOffset end,
        decimal kwh,
        CancellationToken cancellationToken)
    {
        var tariff = await db.GetTariffWithDetailsAsync(tariffId, cancellationToken);
        return tariff is null ? 0m : engine.Calculate(tariff, start, end, kwh).SubTotal;
    }
}
