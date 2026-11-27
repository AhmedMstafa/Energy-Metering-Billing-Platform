using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Enums;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Readings;

public sealed record DetectNegativeConsumptionQuery(
    string OrganizationId,
    string RequesterId,
    DetectNegativeConsumptionRequest Data) : IQuery<ApiResponse<DetectNegativeConsumptionResult>>;

public sealed class DetectNegativeConsumptionValidator : AbstractValidator<DetectNegativeConsumptionQuery>
{
    public DetectNegativeConsumptionValidator()
    {
        RuleFor(x => x.Data.ScanPeriodEnd).GreaterThan(x => x.Data.ScanPeriodStart);
    }
}

public sealed class DetectNegativeConsumptionHandler(IApplicationDbContext db)
    : IRequestHandler<DetectNegativeConsumptionQuery, ApiResponse<DetectNegativeConsumptionResult>>
{
    public async Task<ApiResponse<DetectNegativeConsumptionResult>> Handle(
        DetectNegativeConsumptionQuery request,
        CancellationToken cancellationToken)
    {
        var records = db.NegativeConsumptionAnomalies
            .Where(x => x.FlaggedAt >= request.Data.ScanPeriodStart &&
                        x.FlaggedAt <= request.Data.ScanPeriodEnd &&
                        x.DropDifferenceKwh <= request.Data.ThresholdKwh &&
                        x.InvestigationStatus != InvestigationStatus.Dismissed)
            .OrderByDescending(x => x.FlaggedAt)
            .Select(x => new AnomalyRecordDto(
                x.MeterId,
                x.ReadingId,
                x.DropDifferenceKwh,
                x.IsRolloverChecked,
                x.FlaggedAsTamperingRisk))
            .ToList();

        return ApiResponse<DetectNegativeConsumptionResult>.Success("anomalies",
            new DetectNegativeConsumptionResult(records.Count, records));
    }
}
