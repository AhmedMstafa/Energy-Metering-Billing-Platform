using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Features.Billing;

namespace EnergyMetering.API.Endpoints;

public static class BillingEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapEnvelopePost<RunBillingJobRequest, Application.Common.Models.BillingRunDto>(
            "/run-billing-job",
            "RunBillingJob",
            AuthenticationExtensions.WriteScope,
            ["BillingSystem", "BillingAdmin"],
            "Idempotently generate invoices for a billing period.",
            (envelope, organizationId, requesterId) =>
                new Application.Features.Billing.RunBillingJobCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<ExportBillingCsvRequest, CsvExportResult>(
            "/export-billing-CSV",
            "ExportBillingCsv",
            AuthenticationExtensions.ReadScope,
            ["Operator", "Finance"],
            "Export billing cycle data as CSV.",
            (envelope, organizationId, requesterId) =>
                new Application.Features.Billing.ExportBillingCsvQuery(organizationId, requesterId, envelope.Data));
    }
}
