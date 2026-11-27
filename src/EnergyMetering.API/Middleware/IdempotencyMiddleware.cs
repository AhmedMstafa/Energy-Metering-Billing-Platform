using System.Security.Cryptography;
using System.Text;
using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EnergyMetering.API.Middleware;

/// <summary>
/// Requires an Idempotency-Key on every mutating POST and replays cached responses.
/// </summary>
public sealed class IdempotencyMiddleware(
    RequestDelegate next,
    ILogger<IdempotencyMiddleware> logger)
{
    public const string HeaderName = "Idempotency-Key";
    public const string ReplayedHeaderName = "Idempotency-Replayed";

    public async Task InvokeAsync(HttpContext context)
    {
        var idempotency = context.RequestServices.GetRequiredService<IIdempotencyService>();

        if (!IsMutatingMeteringRequest(context))
        {
            await next(context);
            return;
        }

        var key = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
        {
            await ProblemResponses.WriteAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Idempotency-Key required",
                $"Provide a unique '{HeaderName}' header on this endpoint.");
            return;
        }

        context.Request.EnableBuffering();
        string requestBody;
        using (var reader = new StreamReader(
            context.Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 4096,
            leaveOpen: true))
        {
            requestBody = await reader.ReadToEndAsync(context.RequestAborted);
        }
        context.Request.Body.Position = 0;

        var requestHash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{context.Request.Path}|{requestBody}")));

        var cached = await idempotency.GetAsync(key, context.RequestAborted);
        if (cached is not null)
        {
            if (!string.Equals(cached.RequestHash, requestHash, StringComparison.Ordinal))
            {
                await ProblemResponses.WriteAsync(
                    context,
                    StatusCodes.Status409Conflict,
                    "Idempotency key reuse",
                    "This Idempotency-Key was already used with a different request payload.");
                return;
            }

            context.Response.StatusCode = cached.StatusCode;
            context.Response.Headers[ReplayedHeaderName] = "true";
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(cached.ResponseJson, context.RequestAborted);
            return;
        }

        var originalBody = context.Response.Body;
        using var responseBuffer = new MemoryStream();
        context.Response.Body = responseBuffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        responseBuffer.Position = 0;
        string responseJson;
        using (var reader = new StreamReader(responseBuffer, Encoding.UTF8, false, 4096, leaveOpen: true))
        {
            responseJson = await reader.ReadToEndAsync(context.RequestAborted);
        }

        responseBuffer.Position = 0;
        await responseBuffer.CopyToAsync(originalBody, context.RequestAborted);

        if (context.Response.StatusCode is >= StatusCodes.Status200OK and < StatusCodes.Status300MultipleChoices)
        {
            try
            {
                await idempotency.StoreAsync(
                    key,
                    context.Request.Path.Value ?? string.Empty,
                    requestHash,
                    context.Response.StatusCode,
                    responseJson,
                    DateTimeOffset.UtcNow.AddHours(24),
                    context.RequestAborted);
            }
            catch (Exception exception)
            {
                // The response was already delivered; a cache failure must not turn success into an error.
                logger.LogWarning(exception, "Could not cache idempotent response for key {IdempotencyKey}", key);
            }
        }
    }

    private static bool IsMutatingMeteringRequest(HttpContext context) =>
        HttpMethods.IsPost(context.Request.Method) &&
        context.Request.Path.StartsWithSegments(
            EnergyMetering.API.Extensions.EndpointRouteBuilderExtensions.ApiBasePath);
}
