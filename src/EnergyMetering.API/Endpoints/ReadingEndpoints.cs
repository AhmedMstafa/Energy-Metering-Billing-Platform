using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Features.Readings;

namespace EnergyMetering.API.Endpoints;

public static class ReadingEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapEnvelopePost<IngestReadingsBatchRequest, IngestReadingsBatchResult>(
            "/ingest-readings-batch",
            "IngestReadingsBatch",
            AuthenticationExtensions.WriteScope,
            ["MeteringSystem", "FieldOperator"],
            "Ingest a batch of readings with rollover and anomaly detection.",
            (envelope, organizationId, requesterId) =>
                new IngestReadingsBatchCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<CorrectReadingRequest, CorrectReadingResult>(
            "/correct-reading",
            "CorrectReading",
            AuthenticationExtensions.WriteScope,
            ["Operator", "MeterAdmin"],
            "Retroactively correct a reading and create an adjustment line item.",
            (envelope, organizationId, requesterId) =>
                new CorrectReadingCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<DetectNegativeConsumptionRequest, DetectNegativeConsumptionResult>(
            "/detect-negative-consumption",
            "DetectNegativeConsumption",
            AuthenticationExtensions.ReadScope,
            ["Ops", "Support"],
            "Scan for negative consumption anomalies requiring investigation.",
            (envelope, organizationId, requesterId) =>
                new DetectNegativeConsumptionQuery(organizationId, requesterId, envelope.Data));
    }
}
