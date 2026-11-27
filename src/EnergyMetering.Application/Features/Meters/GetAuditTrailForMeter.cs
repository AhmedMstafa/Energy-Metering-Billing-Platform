using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Meters;

public sealed record GetAuditTrailForMeterQuery(
    string OrganizationId,
    string RequesterId,
    AuditTrailRequest Data) : IQuery<ApiResponse<AuditTrailResult>>;

public sealed class GetAuditTrailForMeterValidator : AbstractValidator<GetAuditTrailForMeterQuery>
{
    public GetAuditTrailForMeterValidator()
    {
        RuleFor(x => x.Data.MeterId).NotEmpty();
        RuleFor(x => x.Data.Limit).InclusiveBetween(1, 500);
    }
}

public sealed class GetAuditTrailForMeterHandler(IApplicationDbContext db)
    : IRequestHandler<GetAuditTrailForMeterQuery, ApiResponse<AuditTrailResult>>
{
    public async Task<ApiResponse<AuditTrailResult>> Handle(
        GetAuditTrailForMeterQuery request,
        CancellationToken cancellationToken)
    {
        var entries = db.AuditLogs
            .Where(x => x.OrganizationId == request.OrganizationId &&
                        x.EntityName == "Meter" &&
                        x.EntityId == request.Data.MeterId)
            .OrderByDescending(x => x.Timestamp)
            .Take(request.Data.Limit)
            .Select(x => new AuditEntry(x.Action, x.ActorId, x.Timestamp, x.Summary))
            .ToList();

        return ApiResponse<AuditTrailResult>.Success(request.Data.MeterId,
            new AuditTrailResult(request.Data.MeterId, entries));
    }
}
