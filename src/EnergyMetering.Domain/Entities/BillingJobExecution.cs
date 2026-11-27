using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class BillingJobExecution : BaseEntity, IAggregateRoot
{
    public BillingJobExecution()
    {
    }

    public BillingJobExecution(
        string id,
        string organizationId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        string idempotencyHash,
        DateTimeOffset dueDate)
        : base(id)
    {
        OrganizationId = organizationId;
        BillingPeriodStart = periodStart;
        BillingPeriodEnd = periodEnd;
        IdempotencyHash = idempotencyHash;
        DueDate = dueDate;
        StartedAt = DateTimeOffset.UtcNow;
        Status = BillingJobStatus.Running;
    }

    public string OrganizationId { get; set; } = default!;
    public DateTimeOffset BillingPeriodStart { get; set; }
    public DateTimeOffset BillingPeriodEnd { get; set; }
    public string IdempotencyHash { get; set; } = default!;
    public BillingJobStatus Status { get; set; } = BillingJobStatus.Running;
    public int InvoicesGenerated { get; set; }
    public int InvoicesSkippedAlreadyBilled { get; set; }
    public decimal TotalBilledAmount { get; set; }
    public string Currency { get; set; } = "EGP";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset DueDate { get; set; }
}
