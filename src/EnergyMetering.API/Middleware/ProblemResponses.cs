using Microsoft.AspNetCore.Mvc;

namespace EnergyMetering.API.Middleware;

/// <summary>
/// Writes RFC 7807 ProblemDetails with consistent correlation metadata.
/// </summary>
internal static class ProblemResponses
{
    public static async Task WriteAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        IDictionary<string, string[]>? fieldErrors = null)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path.Value
        };

        problem.Extensions["correlationId"] =
            context.Items["CorrelationId"] as string ?? "unknown";

        if (fieldErrors is { Count: > 0 })
        {
            problem.Extensions["errors"] = fieldErrors;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    }
}
