using EnergyMetering.Application.Common.Models;

namespace EnergyMetering.Application.Features.Billing;

public sealed record RunBillingJobRequest(
    DateTimeOffset BillingPeriodStart,
    DateTimeOffset BillingPeriodEnd,
    string TargetOrganizationId,
    DateTimeOffset DueDate);

public sealed record ExportBillingCsvRequest(string BillingPeriod, bool IncludeLineItems);

public sealed record CsvExportResult(
    string FileId,
    int TotalRows,
    int FileSizeBytes,
    string DownloadUrl,
    string ContentBase64);
