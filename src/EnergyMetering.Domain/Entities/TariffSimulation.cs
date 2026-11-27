using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class TariffSimulation : BaseEntity
{
    public TariffSimulation()
    {
    }

    public TariffSimulation(
        string id,
        string organizationId,
        string meterId,
        string tariffId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd)
        : base(id)
    {
        OrganizationId = organizationId;
        MeterId = meterId;
        TariffId = tariffId;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
    }

    public string OrganizationId { get; set; } = default!;
    public string MeterId { get; set; } = default!;
    public string TariffId { get; set; } = default!;
    public DateTimeOffset PeriodStart { get; set; }
    public DateTimeOffset PeriodEnd { get; set; }
    public decimal CurrentTotalCost { get; set; }
    public decimal SimulatedTotalCost { get; set; }
    public decimal CostDifference { get; set; }
    public string BreakdownJson { get; set; } = "{}";
    public string? BatchId { get; set; }
}
