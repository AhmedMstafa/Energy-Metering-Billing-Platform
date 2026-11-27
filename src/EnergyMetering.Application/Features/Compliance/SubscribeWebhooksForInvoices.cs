using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Exceptions;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Compliance;

public sealed record SubscribeWebhooksForInvoicesCommand(
    string OrganizationId,
    string RequesterId,
    SubscribeWebhooksRequest Data) : ICommand<ApiResponse<WebhookSubscriptionResult>>;

public sealed class SubscribeWebhooksForInvoicesValidator : AbstractValidator<SubscribeWebhooksForInvoicesCommand>
{
    public SubscribeWebhooksForInvoicesValidator()
    {
        RuleFor(x => x.Data.TargetUrl).NotEmpty().Must(x => Uri.TryCreate(x, UriKind.Absolute, out _));
        RuleFor(x => x.Data.Events).NotEmpty();
        RuleFor(x => x.Data.SecretKey).NotEmpty().MinimumLength(8);
    }
}

public sealed class SubscribeWebhooksForInvoicesHandler(IApplicationDbContext db)
    : IRequestHandler<SubscribeWebhooksForInvoicesCommand, ApiResponse<WebhookSubscriptionResult>>
{
    public async Task<ApiResponse<WebhookSubscriptionResult>> Handle(
        SubscribeWebhooksForInvoicesCommand request,
        CancellationToken cancellationToken)
    {
        var subscription = new WebhookSubscription(
            IdGenerator.New("sub_wh"),
            request.OrganizationId,
            request.Data.TargetUrl,
            request.Data.Events,
            request.Data.SecretKey)
        {
            CreatedBy = request.RequesterId
        };

        db.Add(subscription);
        await db.SaveChangesAsync(cancellationToken);

        var result = new WebhookSubscriptionResult(
            subscription.Id,
            subscription.Status,
            subscription.CreatedAt);
        return ApiResponse<WebhookSubscriptionResult>.Success(subscription.Id, result);
    }
}
