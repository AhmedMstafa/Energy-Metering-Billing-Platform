using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Billing;

public sealed record RunBillingJobCommand(
    string OrganizationId,
    string RequesterId,
    RunBillingJobRequest Data) : ICommand<ApiResponse<BillingRunDto>>;

public sealed class RunBillingJobValidator : AbstractValidator<RunBillingJobCommand>
{
    public RunBillingJobValidator()
    {
        RuleFor(x => x.Data.TargetOrganizationId).NotEmpty();
        RuleFor(x => x.Data.BillingPeriodEnd).GreaterThan(x => x.Data.BillingPeriodStart);
        RuleFor(x => x.Data.DueDate).NotEqual(default(DateTimeOffset));
    }
}

public sealed class RunBillingJobHandler(IBillingService billingService)
    : IRequestHandler<RunBillingJobCommand, ApiResponse<BillingRunDto>>
{
    public async Task<ApiResponse<BillingRunDto>> Handle(
        RunBillingJobCommand request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.Data.TargetOrganizationId, request.OrganizationId, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Billing cannot target a different organization.");
        }

        var result = await billingService.RunAsync(
            request.Data.TargetOrganizationId,
            request.Data.BillingPeriodStart,
            request.Data.BillingPeriodEnd,
            request.Data.DueDate,
            request.RequesterId,
            cancellationToken);

        return ApiResponse<BillingRunDto>.Success(result.JobExecutionId, result);
    }
}
