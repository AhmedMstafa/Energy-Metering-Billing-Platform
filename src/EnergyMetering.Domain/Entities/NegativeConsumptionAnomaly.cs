using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class NegativeConsumptionAnomaly : BaseEntity
{
    public NegativeConsumptionAnomaly()
    {
    }

    public NegativeConsumptionAnomaly(
        string id,
        string meterId,
        string readingId,
        decimal previousReadingValue,
        decimal currentReadingValue,
        decimal dropDifferenceKwh,
        bool isRolloverChecked,
        bool flaggedAsTamperingRisk)
        : base(id)
    {
        MeterId = meterId;
        ReadingId = readingId;
        PreviousReadingValue = previousReadingValue;
        CurrentReadingValue = currentReadingValue;
        DropDifferenceKwh = dropDifferenceKwh;
        IsRolloverChecked = isRolloverChecked;
        FlaggedAsTamperingRisk = flaggedAsTamperingRisk;
        InvestigationStatus = InvestigationStatus.Pending;
        FlaggedAt = DateTimeOffset.UtcNow;
    }

    public string MeterId { get; set; } = default!;
    public string ReadingId { get; set; } = default!;
    public decimal PreviousReadingValue { get; set; }
    public decimal CurrentReadingValue { get; set; }
    public decimal DropDifferenceKwh { get; set; }
    public InvestigationStatus InvestigationStatus { get; set; } = InvestigationStatus.Pending;
    public bool IsRolloverChecked { get; set; }
    public bool FlaggedAsTamperingRisk { get; set; }
    public DateTimeOffset FlaggedAt { get; set; }
}
