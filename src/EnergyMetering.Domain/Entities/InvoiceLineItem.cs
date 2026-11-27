using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class InvoiceLineItem : BaseEntity
{
    public InvoiceLineItem()
    {
    }

    public InvoiceLineItem(
        string id,
        string invoiceId,
        LineItemType lineType,
        TimeBandType? timeBand,
        decimal kwh,
        decimal ratePerKwh,
        decimal lineTotal)
        : base(id)
    {
        InvoiceId = invoiceId;
        LineType = lineType;
        TimeBand = timeBand;
        Kwh = kwh;
        RatePerKwh = ratePerKwh;
        LineTotal = lineTotal;
    }

    public string InvoiceId { get; set; } = default!;
    public LineItemType LineType { get; set; }
    public TimeBandType? TimeBand { get; set; }
    public decimal Kwh { get; set; }
    public decimal RatePerKwh { get; set; }
    public decimal LineTotal { get; set; }
}
