namespace EnergyMetering.Application.Features.Compliance;

public sealed record ExportRegulatoryReportRequest(
    string ReportType,
    int PeriodYear,
    int PeriodQuarter,
    string Format);

public sealed record RegulatoryReportResult(
    string ReportId,
    decimal TotalMWhSupplied,
    decimal PeakHourKwh,
    int AnomalousMetersReported,
    string DownloadUrl);

public sealed record QueryCustomerConsumptionRequest(
    string CustomerId,
    DateTimeOffset FromDate,
    DateTimeOffset ToDate,
    string Interval);

public sealed record ConsumptionIntervalDto(
    string Date,
    decimal Kwh,
    decimal PeakKwh,
    decimal OffPeakKwh);

public sealed record CustomerConsumptionResult(
    string CustomerId,
    decimal TotalKwh,
    decimal TotalCost,
    IReadOnlyList<ConsumptionIntervalDto> Intervals);

public sealed record SubscribeWebhooksRequest(
    string TargetUrl,
    IReadOnlyList<string> Events,
    string SecretKey);

public sealed record WebhookSubscriptionResult(
    string SubscriptionId,
    string Status,
    DateTimeOffset CreatedAt);
