using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Application.Common.Models;

public sealed record BandCostDto(
    TimeBandType Band,
    decimal Kwh,
    decimal RatePerKwh,
    decimal Cost);

public sealed record TariffCalculationDto(
    decimal TotalKwh,
    decimal SubTotal,
    IReadOnlyList<BandCostDto> Bands);

public sealed record BillingRunDto(
    string JobExecutionId,
    string Status,
    int InvoicesGenerated,
    int InvoicesSkippedAlreadyBilled,
    decimal TotalBilledAmount,
    string Currency);

public sealed record IdempotencyRecordDto(int StatusCode, string ResponseJson, string RequestHash);

public sealed record PaymentMatchResultDto(int AutoMatchedCount, int UnmatchedCount);
