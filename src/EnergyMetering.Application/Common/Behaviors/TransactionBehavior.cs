using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnergyMetering.Application.Common.Behaviors;

/// <summary>
/// Wraps every command in one atomic database transaction.
/// Providers without transaction support (e.g. in-memory test stores) fall back to direct execution.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(
    IApplicationDbContext db,
    ILogger<TransactionBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ITransactionalRequest)
        {
            return await next();
        }

        ITransaction? transaction = null;
        try
        {
            transaction = await db.BeginTransactionAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            logger.LogDebug(exception, "Current persistence provider does not support transactions");
        }

        if (transaction is null)
        {
            return await next();
        }

        await using (transaction)
        {
            try
            {
                var response = await next();
                await transaction.CommitAsync(cancellationToken);
                return response;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}
