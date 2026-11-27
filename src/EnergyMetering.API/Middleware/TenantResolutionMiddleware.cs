using System.Text.Json;
using EnergyMetering.API.Extensions;

namespace EnergyMetering.API.Middleware;

/// <summary>
/// Resolves the tenant from the request envelope/header and enforces that it matches
/// the authenticated principal's organization claim.
/// </summary>
public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public const string OrganizationItemKey = "OrganizationId";
    public const string RequesterItemKey = "RequesterId";
    public const string OrganizationHeaderName = "X-Organization-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsMeteringApiPath(context))
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();
        string? envelopeOrganizationId = null;
        string? envelopeRequesterId = null;

        if (context.Request.ContentLength is > 0)
        {
            try
            {
                using var document = await JsonDocument.ParseAsync(
                    context.Request.Body,
                    cancellationToken: context.RequestAborted);

                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (document.RootElement.TryGetProperty("organizationId", out var organizationElement) &&
                        organizationElement.ValueKind == JsonValueKind.String)
                    {
                        envelopeOrganizationId = organizationElement.GetString();
                    }

                    if (document.RootElement.TryGetProperty("requesterId", out var requesterElement) &&
                        requesterElement.ValueKind == JsonValueKind.String)
                    {
                        envelopeRequesterId = requesterElement.GetString();
                    }
                }
            }
            catch (JsonException)
            {
                // Malformed JSON is reported by model binding with field-level details.
            }

            context.Request.Body.Position = 0;
        }

        var organizationId =
            envelopeOrganizationId ??
            context.Request.Headers[OrganizationHeaderName].FirstOrDefault() ??
            context.Request.Query["organizationId"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(organizationId))
        {
            await ProblemResponses.WriteAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Tenant required",
                "Provide organizationId in the request envelope or X-Organization-Id header.");
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var claimOrganizationId =
                context.User.FindFirst("organization_id")?.Value ??
                context.User.FindFirst("organizationId")?.Value ??
                context.User.FindFirst("org_id")?.Value;

            if (string.IsNullOrWhiteSpace(claimOrganizationId) ||
                !string.Equals(claimOrganizationId, organizationId, StringComparison.Ordinal))
            {
                await ProblemResponses.WriteAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    "Tenant mismatch",
                    "The requested organizationId does not match the authenticated tenant context.");
                return;
            }
        }

        context.Items[OrganizationItemKey] = organizationId;
        context.Items[RequesterItemKey] =
            envelopeRequesterId ??
            context.User.FindFirst("sub")?.Value ??
            "anonymous";

        await next(context);
    }

    private static bool IsMeteringApiPath(HttpContext context) =>
        context.Request.Path.StartsWithSegments(
            EnergyMetering.API.Extensions.EndpointRouteBuilderExtensions.ApiBasePath);
}
