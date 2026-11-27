using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Application.Features.Meters;

public sealed record MeterLocationDto(string? Address, decimal? Latitude, decimal? Longitude);

public sealed record RegisterMeterRequest(
    string SerialNumber,
    MeterType MeterType,
    int DialDigits,
    decimal MaxMeterValue,
    DateTimeOffset InstallationDate,
    string CustomerId,
    string? TariffId,
    MeterLocationDto? Location);

public sealed record RegisterMeterResult(
    string MeterId,
    string SerialNumber,
    string Status,
    DateTimeOffset RegisteredAt);

public sealed record BulkMeterRequest(
    string SerialNumber,
    MeterType MeterType,
    int DialDigits,
    decimal MaxMeterValue,
    DateTimeOffset InstallationDate,
    string CustomerId,
    string? TariffId);

public sealed record BulkImportMetersRequest(string BatchReference, IReadOnlyList<BulkMeterRequest> Meters);

public sealed record ImportError(string SerialNumber, string Reason);

public sealed record BulkImportResult(
    string BatchId,
    int TotalCount,
    int ImportedCount,
    int FailedCount,
    IReadOnlyList<ImportError> Errors);

public sealed record DeactivateMeterRequest(
    string MeterId,
    string DeactivationReason,
    decimal? FinalReading);

public sealed record DeactivateMeterResult(
    string MeterId,
    string Status,
    string? FinalReadingId,
    DateTimeOffset DeactivatedAt);

public sealed record TelemetryRequest(string MeterId, int TimeWindowMinutes);

public sealed record TelemetryResult(
    string MeterId,
    decimal VoltageL1,
    decimal FrequencyHz,
    decimal PowerFactor,
    int LastSignalStrengthDbm,
    int ReadingsInWindow);

public sealed record UploadCalibrationRequest(
    string MeterId,
    string CalibrationCertificateNumber,
    decimal MultiplierFactor,
    decimal OffsetKwh,
    string CertifiedBy);

public sealed record UploadCalibrationResult(
    string CalibrationId,
    DateTimeOffset AppliedFrom,
    string Status);

public sealed record AuditTrailRequest(string MeterId, int Limit);

public sealed record AuditEntry(string Action, string Actor, DateTimeOffset Timestamp, string? Summary);

public sealed record AuditTrailResult(string MeterId, IReadOnlyList<AuditEntry> AuditTrail);
