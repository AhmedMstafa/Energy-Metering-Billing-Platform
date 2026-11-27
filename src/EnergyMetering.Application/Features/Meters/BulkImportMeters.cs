using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Meters;

public sealed record BulkImportMetersCommand(
    string OrganizationId,
    string RequesterId,
    BulkImportMetersRequest Data) : ICommand<ApiResponse<BulkImportResult>>;

public sealed class BulkImportMetersValidator : AbstractValidator<BulkImportMetersCommand>
{
    public BulkImportMetersValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.Data.BatchReference).NotEmpty();
        RuleFor(x => x.Data.Meters).NotEmpty();
    }
}

public sealed class BulkImportMetersHandler(IApplicationDbContext db) : IRequestHandler<BulkImportMetersCommand, ApiResponse<BulkImportResult>>
{
    public async Task<ApiResponse<BulkImportResult>> Handle(
        BulkImportMetersCommand request,
        CancellationToken cancellationToken)
    {
        var batchId = IdGenerator.New("btch");
        var existingSerials = (db.Meters
                .Select(x => x.SerialNumber)
                .ToList())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var imported = 0;
        var errors = new List<ImportError>();

        foreach (var item in request.Data.Meters)
        {
            if (string.IsNullOrWhiteSpace(item.SerialNumber))
            {
                errors.Add(new ImportError(item.SerialNumber ?? string.Empty, "Serial number is required"));
                continue;
            }

            if (!existingSerials.Add(item.SerialNumber))
            {
                errors.Add(new ImportError(item.SerialNumber, "Duplicate serial number already exists"));
                continue;
            }

            if (item.DialDigits <= 0 || item.MaxMeterValue <= 0)
            {
                errors.Add(new ImportError(item.SerialNumber, "Dial digits and maximum meter value must be positive"));
                continue;
            }

            var meter = new Meter(
                IdGenerator.New("mtr"),
                request.OrganizationId,
                item.SerialNumber,
                item.MeterType,
                item.DialDigits,
                item.MaxMeterValue.Round4(),
                item.CustomerId,
                item.InstallationDate == default ? DateTimeOffset.UtcNow : item.InstallationDate,
                item.TariffId)
            {
                CreatedBy = request.RequesterId
            };
            db.Add(meter);
            imported++;
        }

        await db.SaveChangesAsync(cancellationToken);

        var result = new BulkImportResult(
            batchId,
            request.Data.Meters.Count,
            imported,
            errors.Count,
            errors);
        return ApiResponse<BulkImportResult>.Success(batchId, result);
    }
}
