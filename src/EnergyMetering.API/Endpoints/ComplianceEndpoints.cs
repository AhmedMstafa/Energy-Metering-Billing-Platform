using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Features.Compliance;

namespace EnergyMetering.API.Endpoints;

public static class ComplianceEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapEnvelopePost<ExportRegulatoryReportRequest, RegulatoryReportResult>(
            "/export-regulatory-report",
            "ExportRegulatoryReport",
            AuthenticationExtensions.ReadScope,
            ["Regulatory", "Admin"],
            "Generate a regulatory compliance summary report.",
            (envelope, organizationId, requesterId) =>
                new ExportRegulatoryReportQuery(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<QueryCustomerConsumptionRequest, CustomerConsumptionResult>(
            "/query-customer-consumption",
            "QueryCustomerConsumption",
            AuthenticationExtensions.ReadScope,
            ["CustomerService", "Customer"],
            "Query aggregated consumption and cost for a customer.",
            (envelope, organizationId, requesterId) =>
                new QueryCustomerConsumptionQuery(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<SubscribeWebhooksRequest, WebhookSubscriptionResult>(
            "/subscribe-webhooks-for-invoices",
            "SubscribeWebhooksForInvoices",
            AuthenticationExtensions.WriteScope,
            ["Integration", "BillingAdmin"],
            "Register webhook callbacks for billing events.",
            (envelope, organizationId, requesterId) =>
                new SubscribeWebhooksForInvoicesCommand(organizationId, requesterId, envelope.Data));
    }
}
