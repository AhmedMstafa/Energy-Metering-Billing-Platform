using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Application.Features.Meters;

namespace EnergyMetering.API.Endpoints;

public static class MeterEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapEnvelopePost<RegisterMeterRequest, RegisterMeterResult>(
            "/register-meter",
            "RegisterMeter",
            AuthenticationExtensions.WriteScope,
            ["FieldOperator", "MeterAdmin"],
            "Onboard a new smart or standard electricity meter.",
            (envelope, organizationId, requesterId) =>
                new RegisterMeterCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<BulkImportMetersRequest, BulkImportResult>(
            "/bulk-import-meter-registrations",
            "BulkImportMeterRegistrations",
            AuthenticationExtensions.WriteScope,
            ["FieldOperator", "MeterAdmin"],
            "Bulk onboard meters from a JSON batch.",
            (envelope, organizationId, requesterId) =>
                new BulkImportMetersCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<DeactivateMeterRequest, DeactivateMeterResult>(
            "/deactivate-meter",
            "DeactivateMeter",
            AuthenticationExtensions.WriteScope,
            ["MeterAdmin", "FieldOperator"],
            "Decommission a meter and capture its final reading.",
            (envelope, organizationId, requesterId) =>
                new DeactivateMeterCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<TelemetryRequest, TelemetryResult>(
            "/get-reading-telemetry",
            "GetReadingTelemetry",
            AuthenticationExtensions.ReadScope,
            ["Support", "Engineer"],
            "Retrieve diagnostic telemetry for a meter.",
            (envelope, organizationId, requesterId) =>
                new GetReadingTelemetryQuery(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<UploadCalibrationRequest, UploadCalibrationResult>(
            "/upload-calibration-data",
            "UploadCalibrationData",
            AuthenticationExtensions.WriteScope,
            ["Engineer"],
            "Record a calibration multiplier and offset for a meter.",
            (envelope, organizationId, requesterId) =>
                new UploadCalibrationDataCommand(organizationId, requesterId, envelope.Data));

        group.MapEnvelopePost<AuditTrailRequest, AuditTrailResult>(
            "/get-audit-trail-for-meter",
            "GetAuditTrailForMeter",
            AuthenticationExtensions.ReadScope,
            ["Auditor", "Admin"],
            "Query the immutable audit trail for a meter.",
            (envelope, organizationId, requesterId) =>
                new GetAuditTrailForMeterQuery(organizationId, requesterId, envelope.Data));
    }
}
