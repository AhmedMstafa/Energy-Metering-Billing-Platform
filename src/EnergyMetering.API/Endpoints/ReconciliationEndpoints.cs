using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Features.Reconciliation;

namespace EnergyMetering.API.Endpoints;

public static class ReconciliationEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapEnvelopePost<ImportBankStatementRequest, ImportBankStatementResult>(
            "/import-bank-statement-for-reconciliation",
            "ImportBankStatementForReconciliation",
            AuthenticationExtensions.WriteScope,
            ["Finance"],
            "Import a bank statement and auto-match transactions to invoices.",
            (envelope, organizationId, requesterId) =>
                new ImportBankStatementCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<ManualReconciliationMatchRequest, ManualReconciliationMatchResult>(
            "/manual-reconciliation-match",
            "ManualReconciliationMatch",
            AuthenticationExtensions.WriteScope,
            ["Finance", "Operator"],
            "Manually allocate an unmatched transaction to an open invoice.",
            (envelope, organizationId, requesterId) =>
                new ManualReconciliationMatchCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<GenerateSettlementSummaryRequest, SettlementSummaryResult>(
            "/generate-settlement-summary",
            "GenerateSettlementSummary",
            AuthenticationExtensions.ReadScope,
            ["SettlementAdmin", "Finance"],
            "Generate a settlement summary for a cycle.",
            (envelope, organizationId, requesterId) =>
                new GenerateSettlementSummaryQuery(organizationId, requesterId, envelope.Data));
    }
}
