using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Compliance;

public sealed record ExportRegulatoryReportQuery(
    string OrganizationId,
    string RequesterId,
    ExportRegulatoryReportRequest Data) : IQuery<ApiResponse<RegulatoryReportResult>>;

public sealed class ExportRegulatoryReportValidator : AbstractValidator<ExportRegulatoryReportQuery>
{
    public ExportRegulatoryReportValidator()
    {
        RuleFor(x => x.Data.ReportType).NotEmpty();
        RuleFor(x => x.Data.PeriodQuarter).InclusiveBetween(1, 4);
        RuleFor(x => x.Data.Format).Must(x => x is "JSON" or "CSV");
    }
}

public sealed class ExportRegulatoryReportHandler(IApplicationDbContext db)
    : IRequestHandler<ExportRegulatoryReportQuery, ApiResponse<RegulatoryReportResult>>
{
    public async Task<ApiResponse<RegulatoryReportResult>> Handle(
        ExportRegulatoryReportQuery request,
        CancellationToken cancellationToken)
    {
        var startMonth = (request.Data.PeriodQuarter - 1) * 3 + 1;
        var start = new DateTimeOffset(request.Data.PeriodYear, startMonth, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMonths(3);

        var meterIds = db.Meters
            .Where(x => x.OrganizationId == request.OrganizationId)
            .Select(x => x.Id)
            .ToList();
        var readings = db.MeterReadings
            .Where(x => meterIds.Contains(x.MeterId) &&
                        x.ReadingTimestamp >= start &&
                        x.ReadingTimestamp < end &&
                        !x.IsNegativeAnomaly)
            .ToList();

        var totalKwh = readings.Sum(x => x.CalculatedDeltaKwh).Round4();
        var peakKwh = readings
            .Where(x => x.TimeBand == TimeBandType.Peak)
            .Sum(x => x.CalculatedDeltaKwh)
            .Round4();
        var anomalyCount = db.NegativeConsumptionAnomalies
            .Count(x => x.FlaggedAt >= start && x.FlaggedAt < end);

        var reportId = $"rep_reg_{request.Data.PeriodYear}_q{request.Data.PeriodQuarter}";
        var extension = request.Data.Format.Equals("CSV", StringComparison.OrdinalIgnoreCase) ? "csv" : "json";
        var result = new RegulatoryReportResult(
            reportId,
            decimal.Round(totalKwh / 1000m, 4, MidpointRounding.ToEven),
            peakKwh,
            anomalyCount,
            $"/reports/{reportId}.{extension}");

        return await Task.FromResult(ApiResponse<RegulatoryReportResult>.Success(reportId, result));
    }
}
