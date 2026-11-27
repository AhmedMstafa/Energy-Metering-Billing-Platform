using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class Invoice : BaseEntity, IAggregateRoot
{
    public Invoice()
    {
        LineItems = new List<InvoiceLineItem>();
    }

    public Invoice(
        string id,
        string invoiceNumber,
        string meterId,
        string customerId,
        string billingJobId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        DateTimeOffset dueDate)
        : base(id)
    {
        InvoiceNumber = invoiceNumber;
        MeterId = meterId;
        CustomerId = customerId;
        BillingJobId = billingJobId;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        DueDate = dueDate;
        Status = InvoiceStatus.Issued;
        LineItems = new List<InvoiceLineItem>();
    }

    public string InvoiceNumber { get; set; } = default!;
    public string MeterId { get; set; } = default!;
    public string CustomerId { get; set; } = default!;
    public string? BillingJobId { get; set; }
    public DateTimeOffset PeriodStart { get; set; }
    public DateTimeOffset PeriodEnd { get; set; }
    public decimal TotalKwh { get; set; }
    public decimal SubTotalAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;
    public string Currency { get; set; } = "EGP";
    public DateTimeOffset DueDate { get; set; }
    public ICollection<InvoiceLineItem> LineItems { get; set; }

    public void RecalculateTotals()
    {
        SubTotalAmount = LineItems.Sum(item => item.LineTotal);
        TaxAmount = (SubTotalAmount * 0.14m).Round4();
        TotalAmount = (SubTotalAmount + TaxAmount).Round4();
        TotalKwh = LineItems.Sum(item => item.Kwh);
    }
}
