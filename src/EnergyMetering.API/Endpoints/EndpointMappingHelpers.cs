using EnergyMetering.API.Middleware;
using EnergyMetering.Application.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace EnergyMetering.API.Endpoints;

/// <summary>
/// Shared Minimal API mapping for the documented request/response envelope contract.
/// </summary>
internal static class EndpointMappingHelpers
{
    public static RouteHandlerBuilder MapEnvelopePost<TData, TResponse>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        string endpointName,
        string scope,
        IReadOnlyList<string> roles,
        string summary,
        Func<ApiEnvelope<TData>, string, string, IRequest<ApiResponse<TResponse>>> requestFactory)
    {
        return endpoints.MapPost(pattern, async Task<IResult> (
                ApiEnvelope<TData> envelope,
                ISender sender,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                var organizationId =
                    context.Items[TenantResolutionMiddleware.OrganizationItemKey] as string ??
                    envelope.OrganizationId ??
                    string.Empty;
                var requesterId =
                    context.Items[TenantResolutionMiddleware.RequesterItemKey] as string ??
                    envelope.RequesterId ??
                    "anonymous";

                if (envelope.Data is null)
                {
                    return TypedResults.Problem(
                        title: "Request data required",
                        statusCode: StatusCodes.Status400BadRequest,
                        detail: "The request envelope must include a data object.");
                }

                if (!string.IsNullOrWhiteSpace(envelope.OrganizationId) &&
                    !string.Equals(envelope.OrganizationId, organizationId, StringComparison.Ordinal))
                {
                    return TypedResults.Problem(
                        title: "Tenant mismatch",
                        statusCode: StatusCodes.Status403Forbidden,
                        detail: "The envelope organizationId does not match the authenticated tenant context.");
                }

                var request = requestFactory(envelope, organizationId, requesterId);
                var response = await sender.Send(request, cancellationToken);
                return TypedResults.Ok(response);
            })
            .WithName(endpointName)
            .WithSummary(summary)
            .WithMetadata(
                new EndpointScopeAttribute(scope),
                new EndpointRolesAttribute(roles.ToArray()))
            .RequireAuthorization(scope)
            .Produces<ApiResponse<TResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
