using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Tariffs;

public sealed record SimulateTariffOnMeterCommand(
    string OrganizationId,
    string RequesterId,
    SimulateTariffRequest Data) : ICommand<ApiResponse<SimulationResult>>;

public sealed class SimulateTariffOnMeterValidator : AbstractValidator<SimulateTariffOnMeterCommand>
{
    public SimulateTariffOnMeterValidator()
    {
        RuleFor(x => x.Data.MeterId).NotEmpty();
        RuleFor(x => x.Data.TargetTariffId).NotEmpty();
        RuleFor(x => x.Data.SimulationPeriodEnd).GreaterThan(x => x.Data.SimulationPeriodStart);
    }
}

public sealed class SimulateTariffOnMeterHandler(IApplicationDbContext db, ITariffEngine engine)
    : IRequestHandler<SimulateTariffOnMeterCommand, ApiResponse<SimulationResult>>
{
    public async Task<ApiResponse<SimulationResult>> Handle(
        SimulateTariffOnMeterCommand request,
        CancellationToken cancellationToken)
    {
        var meter = db.Meters.FirstOrDefault(
            x => x.Id == request.Data.MeterId && x.OrganizationId == request.OrganizationId);
        if (meter is null)
        {
            throw new NotFoundException("Meter", request.Data.MeterId);
        }

        var target = await db.GetTariffWithDetailsAsync(request.Data.TargetTariffId, cancellationToken);
        if (target is null || target.OrganizationId != request.OrganizationId)
        {
            throw new NotFoundException("Tariff", request.Data.TargetTariffId);
        }

        var current = meter.TariffId is null
            ? null
            : await db.GetTariffWithDetailsAsync(meter.TariffId, cancellationToken);

        var kwh = (db.MeterReadings
                .Where(x => x.MeterId == meter.Id &&
                            x.ReadingTimestamp >= request.Data.SimulationPeriodStart &&
                            x.ReadingTimestamp <= request.Data.SimulationPeriodEnd &&
                            !x.IsNegativeAnomaly &&
                            !x.IsCorrected)
                .ToList())
            .Sum(x => x.CalculatedDeltaKwh)
            .Round4();

        var simulated = engine.Calculate(target, request.Data.SimulationPeriodStart, request.Data.SimulationPeriodEnd, kwh);
        var currentCost = current is null
            ? 0m
            : engine.Calculate(current, request.Data.SimulationPeriodStart, request.Data.SimulationPeriodEnd, kwh).SubTotal;

        var breakdown = simulated.Bands.ToDictionary(
            x => x.Band.ToString(),
            x => new BandBreakdownDto(x.Kwh, x.Cost));

        db.Add(new TariffSimulation(
            IdGenerator.New("sim"),
            request.OrganizationId,
            meter.Id,
            target.Id,
            request.Data.SimulationPeriodStart,
            request.Data.SimulationPeriodEnd)
        {
            CurrentTotalCost = currentCost,
            SimulatedTotalCost = simulated.SubTotal,
            CostDifference = (simulated.SubTotal - currentCost).Round4(),
            BreakdownJson = System.Text.Json.JsonSerializer.Serialize(breakdown),
            CreatedBy = request.RequesterId
        });
        await db.SaveChangesAsync(cancellationToken);

        var result = new SimulationResult(
            currentCost,
            simulated.SubTotal,
            (simulated.SubTotal - currentCost).Round4(),
            breakdown);
        return ApiResponse<SimulationResult>.Success(meter.Id, result);
    }
}
