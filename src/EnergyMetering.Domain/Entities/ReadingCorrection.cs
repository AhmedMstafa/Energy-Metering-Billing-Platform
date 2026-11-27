using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class ReadingCorrection : BaseEntity
{
    public ReadingCorrection()
    {
    }

    public ReadingCorrection(
        string id,
        string readingId,
        decimal previousRawValue,
        decimal correctedRawValue,
        decimal deltaDifferenceKwh,
        string reasonCode,
        string auditReason,
        string correctedBy)
        : base(id)
    {
        ReadingId = readingId;
        PreviousRawValue = previousRawValue;
        CorrectedRawValue = correctedRawValue;
        DeltaDifferenceKwh = deltaDifferenceKwh;
        ReasonCode = reasonCode;
        AuditReason = auditReason;
        CorrectedBy = correctedBy;
    }

    public string ReadingId { get; set; } = default!;
    public decimal PreviousRawValue { get; set; }
    public decimal CorrectedRawValue { get; set; }
    public decimal DeltaDifferenceKwh { get; set; }
    public string ReasonCode { get; set; } = default!;
    public string AuditReason { get; set; } = default!;
    public string CorrectedBy { get; set; } = default!;
}
