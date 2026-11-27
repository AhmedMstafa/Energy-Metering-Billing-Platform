using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class MeterCalibration : BaseEntity
{
    public MeterCalibration()
    {
    }

    public MeterCalibration(
        string id,
        string meterId,
        string certificateNumber,
        decimal multiplierFactor,
        decimal offsetKwh,
        string certifiedBy)
        : base(id)
    {
        MeterId = meterId;
        CertificateNumber = certificateNumber;
        MultiplierFactor = multiplierFactor;
        OffsetKwh = offsetKwh;
        CertifiedBy = certifiedBy;
        AppliedFrom = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public string MeterId { get; set; } = default!;
    public string CertificateNumber { get; set; } = default!;
    public decimal MultiplierFactor { get; set; } = 1.0000m;
    public decimal OffsetKwh { get; set; }
    public string CertifiedBy { get; set; } = default!;
    public DateTimeOffset AppliedFrom { get; set; }
    public bool IsActive { get; set; } = true;
}
