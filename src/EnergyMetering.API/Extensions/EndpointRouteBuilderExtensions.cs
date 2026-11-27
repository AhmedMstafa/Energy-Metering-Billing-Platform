using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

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

        // Phase 6 maps the meter, reading, tariff, billing, reconciliation and compliance endpoints.

        return endpoints;
    }
}
