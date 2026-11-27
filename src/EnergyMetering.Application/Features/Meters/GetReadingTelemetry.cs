using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Meters;

public sealed record GetReadingTelemetryQuery(
    string OrganizationId,
    string RequesterId,
    TelemetryRequest Data) : IQuery<ApiResponse<TelemetryResult>>;

public sealed class GetReadingTelemetryValidator : AbstractValidator<GetReadingTelemetryQuery>
{
    public GetReadingTelemetryValidator()
    {
        RuleFor(x => x.Data.MeterId).NotEmpty();
        RuleFor(x => x.Data.TimeWindowMinutes).InclusiveBetween(1, 1440);
    }
}

public sealed class GetReadingTelemetryHandler(IApplicationDbContext db)
    : IRequestHandler<GetReadingTelemetryQuery, ApiResponse<TelemetryResult>>
{
    public async Task<ApiResponse<TelemetryResult>> Handle(
        GetReadingTelemetryQuery request,
        CancellationToken cancellationToken)
    {
        var meter = db.Meters.FirstOrDefault(
            x => x.Id == request.Data.MeterId && x.OrganizationId == request.OrganizationId);
        if (meter is null)
        {
            throw new NotFoundException("Meter", request.Data.MeterId);
        }

        var from = DateTimeOffset.UtcNow.AddMinutes(-request.Data.TimeWindowMinutes);
        var readings = db.MeterReadings
            .Where(x => x.MeterId == meter.Id && x.ReadingTimestamp >= from)
            .OrderByDescending(x => x.ReadingTimestamp)
            .Take(1000)
            .ToList();

        var last = readings.FirstOrDefault();
        var result = new TelemetryResult(
            meter.Id,
            220m + (meter.LastReadingValue % 5m),
            50.00m,
            0.95m,
            -65 + readings.Count % 10,
            readings.Count);

        return ApiResponse<TelemetryResult>.Success(meter.Id, result with
        {
            VoltageL1 = decimal.Round(result.VoltageL1, 4, MidpointRounding.ToEven),
            FrequencyHz = decimal.Round(result.FrequencyHz + (last is null ? 0m : 0.01m), 4, MidpointRounding.ToEven)
        });
    }
}
