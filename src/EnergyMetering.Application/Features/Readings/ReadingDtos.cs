using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Application.Features.Readings;

public sealed record ReadingInputDto(
    string MeterId,
    DateTimeOffset Timestamp,
    decimal ReadingValue,
    ReadingType ReadingType,
    TimeBandType TimeBand);

public sealed record IngestReadingsBatchRequest(string BatchId, IReadOnlyList<ReadingInputDto> Readings);

public sealed record IngestedReadingDto(string ReadingId, string MeterId, decimal CalculatedDeltaKwh);

public sealed record IngestReadingsBatchResult(
    int AcceptedCount,
    int RolloversDetected,
    int AnomaliesFlagged,
    IReadOnlyList<IngestedReadingDto> IngestedReadings);

public sealed record CorrectReadingRequest(
    string ReadingId,
    decimal CorrectedReadingValue,
    string ReasonCode,
    string AuditReason);

public sealed record CorrectReadingResult(
    string CorrectionId,
    decimal PreviousValue,
    decimal NewValue,
    decimal AdjustedDeltaKwh,
    string? AffectedInvoiceId,
    string AdjustmentStatus);

public sealed record DetectNegativeConsumptionRequest(
    DateTimeOffset ScanPeriodStart,
    DateTimeOffset ScanPeriodEnd,
    decimal ThresholdKwh);

public sealed record AnomalyRecordDto(
    string MeterId,
    string ReadingId,
    decimal DropKwh,
    bool IsRolloverChecked,
    bool FlaggedAsTamperingRisk);

public sealed record DetectNegativeConsumptionResult(
    int AnomaliesDetected,
    IReadOnlyList<AnomalyRecordDto> Records);
