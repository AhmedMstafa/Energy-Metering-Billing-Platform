using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Meters;

public sealed record UploadCalibrationDataCommand(
    string OrganizationId,
    string RequesterId,
    UploadCalibrationRequest Data) : ICommand<ApiResponse<UploadCalibrationResult>>;

public sealed class UploadCalibrationDataValidator : AbstractValidator<UploadCalibrationDataCommand>
{
    public UploadCalibrationDataValidator()
    {
        RuleFor(x => x.Data.MeterId).NotEmpty();
        RuleFor(x => x.Data.CalibrationCertificateNumber).NotEmpty();
        RuleFor(x => x.Data.MultiplierFactor).GreaterThan(0);
        RuleFor(x => x.Data.CertifiedBy).NotEmpty();
    }
}

public sealed class UploadCalibrationDataHandler(IApplicationDbContext db)
    : IRequestHandler<UploadCalibrationDataCommand, ApiResponse<UploadCalibrationResult>>
{
    public async Task<ApiResponse<UploadCalibrationResult>> Handle(
        UploadCalibrationDataCommand request,
        CancellationToken cancellationToken)
    {
        var meter = db.Meters.FirstOrDefault(
            x => x.Id == request.Data.MeterId && x.OrganizationId == request.OrganizationId);
        if (meter is null)
        {
            throw new NotFoundException("Meter", request.Data.MeterId);
        }

        var previous = db.MeterCalibrations
            .Where(x => x.MeterId == meter.Id && x.IsActive)
            .ToList();
        foreach (var calibration in previous)
        {
            calibration.IsActive = false;
        }

        var created = new MeterCalibration(
            IdGenerator.New("cal"),
            meter.Id,
            request.Data.CalibrationCertificateNumber,
            request.Data.MultiplierFactor,
            request.Data.OffsetKwh,
            request.Data.CertifiedBy)
        {
            CreatedBy = request.RequesterId
        };
        db.Add(created);
        await db.SaveChangesAsync(cancellationToken);

        return ApiResponse<UploadCalibrationResult>.Success(created.Id, new UploadCalibrationResult(
            created.Id,
            created.AppliedFrom,
            created.IsActive ? "Active" : "Inactive"));
    }
}
