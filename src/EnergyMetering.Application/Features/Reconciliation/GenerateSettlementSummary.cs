using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Reconciliation;

public sealed record GenerateSettlementSummaryQuery(
    string OrganizationId,
    string RequesterId,
    GenerateSettlementSummaryRequest Data) : IQuery<ApiResponse<SettlementSummaryResult>>;

public sealed class GenerateSettlementSummaryValidator : AbstractValidator<GenerateSettlementSummaryQuery>
{
    public GenerateSettlementSummaryValidator()
    {
        RuleFor(x => x.Data.SettlementCycle)
            .NotEmpty()
            .Matches(@"^\d{4}-M(0[1-9]|1[0-2])$");
    }
}

public sealed class GenerateSettlementSummaryHandler(IApplicationDbContext db)
    : IRequestHandler<GenerateSettlementSummaryQuery, ApiResponse<SettlementSummaryResult>>
{
    public async Task<ApiResponse<SettlementSummaryResult>> Handle(
        GenerateSettlementSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var parts = request.Data.SettlementCycle.Split('-');
        var year = int.Parse(parts[0]);
        var month = int.Parse(parts[1][1..]);
        var start = new DateTimeOffset(year, month, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMonths(1);

        var meterIds = db.Meters
            .Where(x => x.OrganizationId == request.OrganizationId)
            .Select(x => x.Id)
            .ToList();
        var revenue = db.Invoices
            .Where(x => meterIds.Contains(x.MeterId) && x.PeriodStart >= start && x.PeriodStart < end)
            .ToList()
            .Sum(x => x.TotalAmount)
            .Round4();
        var transmission = (revenue * 0.25m).Round4();
        var settlementId = $"set_{year}{month:00}_01";

        var result = new SettlementSummaryResult(
            settlementId,
            revenue,
            transmission,
            (revenue - transmission).Round4());

        return await Task.FromResult(ApiResponse<SettlementSummaryResult>.Success(settlementId, result));
    }
}
