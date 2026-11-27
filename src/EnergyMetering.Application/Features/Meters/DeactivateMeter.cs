using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Meters;

public sealed record DeactivateMeterCommand(
    string OrganizationId,
    string RequesterId,
    DeactivateMeterRequest Data) : ICommand<ApiResponse<DeactivateMeterResult>>;

public sealed class DeactivateMeterValidator : AbstractValidator<DeactivateMeterCommand>
{
    public DeactivateMeterValidator()
    {
        RuleFor(x => x.Data.MeterId).NotEmpty();
        RuleFor(x => x.Data.DeactivationReason).NotEmpty();
    }
}

public sealed class DeactivateMeterHandler(IApplicationDbContext db) : IRequestHandler<DeactivateMeterCommand, ApiResponse<DeactivateMeterResult>>
{
    public async Task<ApiResponse<DeactivateMeterResult>> Handle(
        DeactivateMeterCommand request,
        CancellationToken cancellationToken)
    {
        var meter = db.Meters.FirstOrDefault(
            x => x.Id == request.Data.MeterId && x.OrganizationId == request.OrganizationId);
        if (meter is null)
        {
            throw new NotFoundException("Meter", request.Data.MeterId);
        }

        string? finalReadingId = null;
        if (request.Data.FinalReading is not null)
        {
            var reading = MeterReading.Create(
                meter,
                DateTimeOffset.UtcNow,
                request.Data.FinalReading.Value,
                TimeBandType.OffPeak);
            db.Add(reading);
            meter.ApplyReading(request.Data.FinalReading.Value);
            finalReadingId = reading.Id;
        }

        var deactivatedAt = DateTimeOffset.UtcNow;
        meter.Deactivate(deactivatedAt, request.Data.DeactivationReason);
        db.Add(new AuditLog(
            IdGenerator.New("aud"),
            request.OrganizationId,
            "Meter",
            meter.Id,
            "DEACTIVATE_METER",
            request.RequesterId,
            "{}",
            $"Deactivated meter: {request.Data.DeactivationReason}"));

        await db.SaveChangesAsync(cancellationToken);

        return ApiResponse<DeactivateMeterResult>.Success(meter.Id, new DeactivateMeterResult(
            meter.Id,
            meter.Status.ToString(),
            finalReadingId,
            deactivatedAt));
    }
}
