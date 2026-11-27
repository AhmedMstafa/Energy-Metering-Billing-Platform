using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;
using EnergyMetering.Domain.Exceptions;

namespace EnergyMetering.Domain.Entities;

public sealed class Meter : BaseEntity, IAggregateRoot
{
    public Meter()
    {
    }

    public Meter(
        string id,
        string organizationId,
        string serialNumber,
        MeterType meterType,
        int dialDigits,
        decimal maxMeterValue,
        string customerId,
        DateTimeOffset installationDate,
        string? tariffId = null)
        : base(id)
    {
        if (dialDigits <= 0)
        {
            throw new DomainValidationException("Dial digits must be positive.");
        }

        if (maxMeterValue <= 0)
        {
            throw new DomainValidationException("Maximum meter value must be positive.");
        }

        OrganizationId = organizationId;
        SerialNumber = serialNumber;
        MeterType = meterType;
        DialDigits = dialDigits;
        MaxMeterValue = maxMeterValue;
        CustomerId = customerId;
        TariffId = tariffId;
        InstallationDate = installationDate;
        Status = MeterStatus.Active;
    }

    public string OrganizationId { get; set; } = default!;
    public string SerialNumber { get; set; } = default!;
    public MeterType MeterType { get; set; }
    public int DialDigits { get; set; } = 6;
    public decimal MaxMeterValue { get; set; }
    public MeterStatus Status { get; set; } = MeterStatus.Active;
    public string CustomerId { get; set; } = default!;
    public string? TariffId { get; set; }
    public DateTimeOffset InstallationDate { get; set; }
    public DateTimeOffset? DeactivatedAt { get; set; }
    public string? LocationAddress { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsBidirectional { get; set; }
    public decimal LastReadingValue { get; set; }
    public bool HasPreviousReading { get; set; }
    public string? DeactivationReason { get; set; }

    public void ApplyReading(decimal rawValue)
    {
        LastReadingValue = rawValue;
        HasPreviousReading = true;
    }

    public void Deactivate(DateTimeOffset deactivatedAt, string reason)
    {
        Status = MeterStatus.Deactivated;
        DeactivatedAt = deactivatedAt;
        DeactivationReason = reason;
    }
}
