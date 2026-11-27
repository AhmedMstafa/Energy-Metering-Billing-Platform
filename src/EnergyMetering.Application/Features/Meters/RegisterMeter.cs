using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Meters;

public sealed record RegisterMeterCommand(
    string OrganizationId,
    string RequesterId,
    RegisterMeterRequest Data) : ICommand<ApiResponse<RegisterMeterResult>>;

public sealed class RegisterMeterValidator : AbstractValidator<RegisterMeterCommand>
{
    public RegisterMeterValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty().MaximumLength(50);
        RuleFor(x => x.RequesterId).NotEmpty();
        RuleFor(x => x.Data.SerialNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Data.CustomerId).NotEmpty();
        RuleFor(x => x.Data.DialDigits).InclusiveBetween(1, 10);
        RuleFor(x => x.Data.MaxMeterValue).GreaterThan(0);
        RuleFor(x => x.Data.InstallationDate).NotEqual(default(DateTimeOffset));
    }
}

public sealed class RegisterMeterHandler(IApplicationDbContext db) : IRequestHandler<RegisterMeterCommand, ApiResponse<RegisterMeterResult>>
{
    public async Task<ApiResponse<RegisterMeterResult>> Handle(
        RegisterMeterCommand request,
        CancellationToken cancellationToken)
    {
        var duplicate = db.Meters.Any(
            x => x.SerialNumber == request.Data.SerialNumber);
        if (duplicate)
        {
            throw new ConflictException($"Meter serial number '{request.Data.SerialNumber}' already exists.");
        }

        var meter = new Meter(
            IdGenerator.New("mtr"),
            request.OrganizationId,
            request.Data.SerialNumber,
            request.Data.MeterType,
            request.Data.DialDigits,
            request.Data.MaxMeterValue.Round4(),
            request.Data.CustomerId,
            request.Data.InstallationDate,
            request.Data.TariffId)
        {
            CreatedBy = request.RequesterId,
            LocationAddress = request.Data.Location?.Address,
            Latitude = request.Data.Location?.Latitude,
            Longitude = request.Data.Location?.Longitude
        };

        db.Add(meter);
        db.Add(new AuditLog(
            IdGenerator.New("aud"),
            request.OrganizationId,
            "Meter",
            meter.Id,
            "REGISTER_METER",
            request.RequesterId,
            "{}",
            $"Registered meter {meter.SerialNumber}"));
        await db.SaveChangesAsync(cancellationToken);

        return ApiResponse<RegisterMeterResult>.Success(meter.Id, new RegisterMeterResult(
            meter.Id,
            meter.SerialNumber,
            meter.Status.ToString(),
            meter.CreatedAt));
    }
}
