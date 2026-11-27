namespace EnergyMetering.Application.Features.Reconciliation;

public sealed record BankTransactionInputDto(
    string TransactionReference,
    DateTimeOffset BookingDate,
    decimal Amount,
    string Narrative,
    string Currency);

public sealed record ImportBankStatementRequest(
    string StatementReference,
    string BankName,
    IReadOnlyList<BankTransactionInputDto> Transactions);

public sealed record ImportBankStatementResult(
    string StatementId,
    int TotalTransactions,
    int AutoMatchedCount,
    int UnmatchedCount);

public sealed record ManualReconciliationMatchRequest(
    string BankTransactionId,
    string InvoiceId,
    decimal AllocatedAmount,
    string? Notes);

public sealed record ManualReconciliationMatchResult(
    string ReconciliationId,
    string InvoiceStatus,
    decimal RemainingUnallocatedAmount);

public sealed record GenerateSettlementSummaryRequest(string SettlementCycle, string OrganizationId);

public sealed record SettlementSummaryResult(
    string SettlementId,
    decimal TotalRetailRevenue,
    decimal GridTransmissionCosts,
    decimal NetSettlementAmount);
