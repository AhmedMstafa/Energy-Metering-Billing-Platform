using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class PaymentReconciliation : BaseEntity
{
    public PaymentReconciliation()
    {
    }

    public PaymentReconciliation(
        string id,
        string bankTransactionId,
        string invoiceId,
        decimal matchedAmount,
        PaymentMatchType matchType,
        string matchedBy)
        : base(id)
    {
        BankTransactionId = bankTransactionId;
        InvoiceId = invoiceId;
        MatchedAmount = matchedAmount;
        MatchType = matchType;
        MatchedBy = matchedBy;
        MatchedAt = DateTimeOffset.UtcNow;
    }

    public string BankTransactionId { get; set; } = default!;
    public string InvoiceId { get; set; } = default!;
    public decimal MatchedAmount { get; set; }
    public PaymentMatchType MatchType { get; set; }
    public string MatchedBy { get; set; } = default!;
    public DateTimeOffset MatchedAt { get; set; }
}
