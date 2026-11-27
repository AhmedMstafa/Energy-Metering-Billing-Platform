using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Compliance;

public sealed record QueryCustomerConsumptionQuery(
    string OrganizationId,
    string RequesterId,
    QueryCustomerConsumptionRequest Data) : IQuery<ApiResponse<CustomerConsumptionResult>>;

public sealed class QueryCustomerConsumptionValidator : AbstractValidator<QueryCustomerConsumptionQuery>
{
    public QueryCustomerConsumptionValidator()
    {
        RuleFor(x => x.Data.CustomerId).NotEmpty();
        RuleFor(x => x.Data.ToDate).GreaterThan(x => x.Data.FromDate);
        RuleFor(x => x.Data.Interval).Must(x => x is "Daily" or "Weekly" or "Monthly");
    }
}

public sealed class QueryCustomerConsumptionHandler(IApplicationDbContext db)
    : IRequestHandler<QueryCustomerConsumptionQuery, ApiResponse<CustomerConsumptionResult>>
{
    public async Task<ApiResponse<CustomerConsumptionResult>> Handle(
        QueryCustomerConsumptionQuery request,
        CancellationToken cancellationToken)
    {
        var meterIds = db.Meters
            .Where(x => x.OrganizationId == request.OrganizationId && x.CustomerId == request.Data.CustomerId)
            .Select(x => x.Id)
            .ToList();

        var readings = db.MeterReadings
            .Where(x => meterIds.Contains(x.MeterId) &&
                        x.ReadingTimestamp >= request.Data.FromDate &&
                        x.ReadingTimestamp <= request.Data.ToDate &&
                        !x.IsNegativeAnomaly &&
                        !x.IsCorrected)
            .ToList();

        var totalKwh = readings.Sum(x => x.CalculatedDeltaKwh).Round4();
        var totalCost = db.Invoices
            .Where(x => meterIds.Contains(x.MeterId) &&
                        x.PeriodStart >= request.Data.FromDate &&
                        x.PeriodStart <= request.Data.ToDate)
            .ToList()
            .Sum(x => x.TotalAmount)
            .Round4();

        var intervals = readings
            .GroupBy(x => BucketKey(x.ReadingTimestamp, request.Data.Interval))
            .OrderBy(x => x.Key)
            .Select(group => new ConsumptionIntervalDto(
                group.Key,
                group.Sum(x => x.CalculatedDeltaKwh).Round4(),
                group.Where(x => x.TimeBand == TimeBandType.Peak).Sum(x => x.CalculatedDeltaKwh).Round4(),
                group.Where(x => x.TimeBand == TimeBandType.OffPeak).Sum(x => x.CalculatedDeltaKwh).Round4()))
            .ToList();

        var result = new CustomerConsumptionResult(request.Data.CustomerId, totalKwh, totalCost, intervals);
        return await Task.FromResult(ApiResponse<CustomerConsumptionResult>.Success(request.Data.CustomerId, result));
    }

    private static string BucketKey(DateTimeOffset timestamp, string interval) => interval switch
    {
        "Monthly" => new DateTime(timestamp.Year, timestamp.Month, 1).ToString("yyyy-MM"),
        "Weekly" => $"{timestamp.Year}-W{System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
            timestamp.DateTime, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday):D2}",
        _ => timestamp.ToString("yyyy-MM-dd")
    };
}
