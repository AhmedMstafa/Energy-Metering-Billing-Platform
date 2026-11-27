using EnergyMetering.API.Endpoints;

namespace EnergyMetering.API.Extensions;

/// <summary>
/// Maps the versioned Minimal API route group for the energy conversion platform.
/// </summary>
public static class EndpointRouteBuilderExtensions
{
    public const string ApiBasePath = "/api/v1/energy_conversion";

    public static IEndpointRouteBuilder MapEnergyMeteringEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(ApiBasePath)
                             .WithTags("Energy Metering & Billing");

        MeterEndpoints.Map(group);
        ReadingEndpoints.Map(group);
        TariffEndpoints.Map(group);
        BillingEndpoints.Map(group);
        ReconciliationEndpoints.Map(group);
        ComplianceEndpoints.Map(group);

        return endpoints;
    }
}
