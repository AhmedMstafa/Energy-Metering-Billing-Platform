using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Domain.Exceptions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EnergyMetering.API.Middleware;

/// <summary>
/// Converts unhandled exceptions into RFC 7807 responses without leaking internals.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(exception, "Response already started when an exception was raised");
                throw;
            }

            await WriteProblemAsync(context, exception);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        switch (exception)
        {
            case ValidationException validation:
            {
                var errors = validation.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        x => x.Key,
                        x => x.Select(error => error.ErrorMessage).ToArray(),
                        StringComparer.Ordinal);
                await ProblemResponses.WriteAsync(
                    context,
                    StatusCodes.Status400BadRequest,
                    "Validation failed",
                    "One or more fields are invalid.",
                    errors);
                return;
            }

            case NotFoundException notFound:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status404NotFound, "Resource not found", notFound.Message);
                return;

            case ConflictException conflict:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status409Conflict, "Conflict", conflict.Message);
                return;

            case ForbiddenException forbidden:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status403Forbidden, "Forbidden", forbidden.Message);
                return;

            case UnauthorizedAccessException unauthorized:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status403Forbidden, "Forbidden", unauthorized.Message);
                return;

            case DomainValidationException domain:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status400BadRequest, "Domain validation failed", domain.Message);
                return;

            case NegativeConsumptionException negative:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status400BadRequest, "Negative consumption rejected", negative.Message);
                return;

            case MeterRolloverException rollover:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status400BadRequest, "Invalid meter rollover", rollover.Message);
                return;

            case DbUpdateException conflictUpdate:
                logger.LogWarning(conflictUpdate, "Persistence conflict on {Path}", context.Request.Path);
                await ProblemResponses.WriteAsync(
                    context,
                    StatusCodes.Status409Conflict,
                    "Persistence conflict",
                    "The request conflicts with existing data (duplicate or constrained record).");
                return;

            case ArgumentException argument:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status400BadRequest, "Invalid argument", argument.Message);
                return;

            case FormatException format:
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status400BadRequest, "Invalid format", format.Message);
                return;

            default:
                logger.LogError(
                    exception,
                    "Unhandled exception for correlation {CorrelationId} on {Method} {Path}",
                    context.Items["CorrelationId"] as string ?? "unknown",
                    context.Request.Method,
                    context.Request.Path);
                await ProblemResponses.WriteAsync(
                    context,
                    StatusCodes.Status500InternalServerError,
                    "Internal server error",
                    "An unexpected error occurred. Quote the correlation id when contacting support.");
                return;
        }
    }
}
