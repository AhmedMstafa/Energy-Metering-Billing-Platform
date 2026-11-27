using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Enums;

namespace EnergyMetering.Domain.Entities;

public sealed class BankTransaction : BaseEntity
{
    public BankTransaction()
    {
    }

    public BankTransaction(
        string id,
        string statementId,
        string organizationId,
        string transactionReference,
        DateTimeOffset bookingDate,
        decimal amount,
        string narrative,
        string currency)
        : base(id)
    {
        StatementId = statementId;
        OrganizationId = organizationId;
        TransactionReference = transactionReference;
        BookingDate = bookingDate;
        Amount = amount;
        Narrative = narrative;
        Currency = currency;
        Status = ReconciliationStatus.Unmatched;
    }

    public string StatementId { get; set; } = default!;
    public string OrganizationId { get; set; } = default!;
    public string TransactionReference { get; set; } = default!;
    public DateTimeOffset BookingDate { get; set; }
    public decimal Amount { get; set; }
    public string Narrative { get; set; } = default!;
    public string Currency { get; set; } = "EGP";
    public decimal AllocatedAmount { get; set; }
    public ReconciliationStatus Status { get; set; } = ReconciliationStatus.Unmatched;
}
