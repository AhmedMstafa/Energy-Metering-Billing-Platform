using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Readings;

public sealed record IngestReadingsBatchCommand(
    string OrganizationId,
    string RequesterId,
    IngestReadingsBatchRequest Data) : ICommand<ApiResponse<IngestReadingsBatchResult>>;

public sealed class IngestReadingsBatchValidator : AbstractValidator<IngestReadingsBatchCommand>
{
    public IngestReadingsBatchValidator()
    {
        RuleFor(x => x.Data.BatchId).NotEmpty();
        RuleFor(x => x.Data.Readings).NotEmpty();
        RuleForEach(x => x.Data.Readings).ChildRules(reading =>
        {
            reading.RuleFor(x => x.MeterId).NotEmpty();
            reading.RuleFor(x => x.ReadingValue).GreaterThanOrEqualTo(0);
        });
    }
}

public sealed class IngestReadingsBatchHandler(IApplicationDbContext db, IRolloverDetector detector)
    : IRequestHandler<IngestReadingsBatchCommand, ApiResponse<IngestReadingsBatchResult>>
{
    public async Task<ApiResponse<IngestReadingsBatchResult>> Handle(
        IngestReadingsBatchCommand request,
        CancellationToken cancellationToken)
    {
        var meterIds = request.Data.Readings.Select(x => x.MeterId).Distinct().ToList();
        var meters = db.Meters
            .Where(x => x.OrganizationId == request.OrganizationId && meterIds.Contains(x.Id))
            .ToList();
        var meterById = meters.ToDictionary(x => x.Id, StringComparer.Ordinal);

        var unknownMeter = meterIds.FirstOrDefault(id => !meterById.ContainsKey(id));
        if (unknownMeter is not null)
        {
            throw new NotFoundException("Meter", unknownMeter);
        }

        var ingested = new List<IngestedReadingDto>();
        var rollovers = 0;
        var anomalies = 0;

        foreach (var input in request.Data.Readings.OrderBy(x => x.Timestamp))
        {
            var meter = meterById[input.MeterId];
            var interpretation = detector.Calculate(
                meter.LastReadingValue,
                input.ReadingValue,
                meter.MaxMeterValue,
                meter.IsBidirectional);

            var reading = MeterReading.Create(
                meter,
                input.Timestamp,
                input.ReadingValue,
                input.TimeBand,
                input.ReadingType,
                request.Data.BatchId);
            db.Add(reading);

            if (reading.IsRollover)
            {
                rollovers++;
            }

            if (reading.IsNegativeAnomaly)
            {
                anomalies++;
                db.Add(new NegativeConsumptionAnomaly(
                    IdGenerator.New("ano"),
                    meter.Id,
                    reading.Id,
                    meter.LastReadingValue,
                    input.ReadingValue,
                    interpretation.DeltaKwh.Round4(),
                    isRolloverChecked: true,
                    flaggedAsTamperingRisk: true)
                {
                    CreatedBy = request.RequesterId
                });
            }

            meter.ApplyReading(input.ReadingValue);
            ingested.Add(new IngestedReadingDto(reading.Id, meter.Id, reading.CalculatedDeltaKwh.Round4()));
        }

        await db.SaveChangesAsync(cancellationToken);

        var result = new IngestReadingsBatchResult(ingested.Count, rollovers, anomalies, ingested);
        return ApiResponse<IngestReadingsBatchResult>.Success(request.Data.BatchId, result);
    }
}
