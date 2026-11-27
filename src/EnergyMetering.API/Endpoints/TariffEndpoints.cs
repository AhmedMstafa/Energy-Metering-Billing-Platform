using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Features.Tariffs;

namespace EnergyMetering.API.Endpoints;

public static class TariffEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapEnvelopePost<CreateTariffRequest, CreateTariffResult>(
            "/create-tariff",
            "CreateTariff",
            AuthenticationExtensions.WriteScope,
            ["BillingAdmin"],
            "Create a Time-of-Use tariff with bands and consumption tiers.",
            (envelope, organizationId, requesterId) =>
                new CreateTariffCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<SimulateTariffRequest, SimulationResult>(
            "/simulate-tariff-on-meter",
            "SimulateTariffOnMeter",
            AuthenticationExtensions.WriteScope,
            ["BillingAdmin", "CustomerService"],
            "Simulate a hypothetical tariff on historical meter intervals.",
            (envelope, organizationId, requesterId) =>
                new SimulateTariffOnMeterCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<ManageTariffSimulationsRequest, BatchSimulationResult>(
            "/manage-tariff-simulations",
            "ManageTariffSimulations",
            AuthenticationExtensions.WriteScope,
            ["Admin", "BillingAdmin"],
            "Batch simulate a proposed tariff across a customer cohort.",
            (envelope, organizationId, requesterId) =>
                new ManageTariffSimulationsCommand(organizationId, requesterId, envelope.Data));
    }
}
