using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class BankStatement : BaseEntity
{
    public BankStatement()
    {
        Transactions = new List<BankTransaction>();
    }

    public BankStatement(string id, string organizationId, string statementReference, string bankName)
        : base(id)
    {
        OrganizationId = organizationId;
        StatementReference = statementReference;
        BankName = bankName;
        ImportedAt = DateTimeOffset.UtcNow;
        Transactions = new List<BankTransaction>();
    }

    public string OrganizationId { get; set; } = default!;
    public string StatementReference { get; set; } = default!;
    public string BankName { get; set; } = default!;
    public DateTimeOffset ImportedAt { get; set; }
    public ICollection<BankTransaction> Transactions { get; set; }
}
