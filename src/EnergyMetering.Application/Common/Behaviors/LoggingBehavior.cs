using System.Diagnostics;
using EnergyMetering.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnergyMetering.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUserService currentUser) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "Handling {RequestName} with correlation {CorrelationId} for user {UserId} in organization {OrganizationId}",
            requestName,
            currentUser.CorrelationId,
            currentUser.UserId ?? "anonymous",
            currentUser.OrganizationId ?? "unspecified");

        try
        {
            return await next();
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation(
                "Handled {RequestName} in {ElapsedMs} ms with correlation {CorrelationId}",
                requestName,
                stopwatch.ElapsedMilliseconds,
                currentUser.CorrelationId);
        }
    }
}
