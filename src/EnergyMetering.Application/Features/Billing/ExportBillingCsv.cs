using System.Text;
using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Billing;

public sealed record ExportBillingCsvQuery(
    string OrganizationId,
    string RequesterId,
    ExportBillingCsvRequest Data) : IQuery<ApiResponse<CsvExportResult>>;

public sealed class ExportBillingCsvValidator : AbstractValidator<ExportBillingCsvQuery>
{
    public ExportBillingCsvValidator()
    {
        RuleFor(x => x.Data.BillingPeriod)
            .NotEmpty()
            .Matches(@"^\d{4}-(0[1-9]|1[0-2])$");
    }
}

public sealed class ExportBillingCsvHandler(IApplicationDbContext db, ICsvExportService csv)
    : IRequestHandler<ExportBillingCsvQuery, ApiResponse<CsvExportResult>>
{
    public async Task<ApiResponse<CsvExportResult>> Handle(
        ExportBillingCsvQuery request,
        CancellationToken cancellationToken)
    {
        var parts = request.Data.BillingPeriod.Split('-');
        var year = int.Parse(parts[0]);
        var month = int.Parse(parts[1]);
        var start = new DateTimeOffset(year, month, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMonths(1);

        var meterIds = db.Meters
            .Where(x => x.OrganizationId == request.OrganizationId)
            .Select(x => x.Id)
            .ToList();

        var invoices = db.Invoices
            .Where(x => meterIds.Contains(x.MeterId) && x.PeriodStart >= start && x.PeriodStart < end)
            .ToList();

        var bytes = csv.ExportBilling(invoices);
        var fileId = $"export_billing_{year}{month:00}.csv";
        var result = new CsvExportResult(
            fileId,
            invoices.Count + 1,
            bytes.Length,
            $"/exports/{fileId}",
            Convert.ToBase64String(bytes));

        return await Task.FromResult(ApiResponse<CsvExportResult>.Success(fileId, result));
    }
}
