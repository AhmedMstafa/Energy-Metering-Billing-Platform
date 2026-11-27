namespace EnergyMetering.API.Middleware;

/// <summary>
/// Enforces endpoint scope and role metadata on the metering API route group.
/// </summary>
public sealed class EndpointAuthorizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var scope = endpoint?.Metadata.GetMetadata<EndpointScopeAttribute>()?.Scope;
        if (!string.IsNullOrWhiteSpace(scope) &&
            !context.User.HasClaim("scope", scope))
        {
            await ProblemResponses.WriteAsync(
                context,
                StatusCodes.Status403Forbidden,
                "Insufficient scope",
                $"The bearer token must grant the '{scope}' scope.");
            return;
        }

        var roles = endpoint?.Metadata.GetMetadata<EndpointRolesAttribute>()?.Roles;
        if (roles is { Count: > 0 } &&
            !roles.Any(role => context.User.IsInRole(role)))
        {
            await ProblemResponses.WriteAsync(
                context,
                StatusCodes.Status403Forbidden,
                "Insufficient role",
                $"One of the following roles is required: {string.Join(", ", roles)}.");
            return;
        }

        await next(context);
    }
}

/// <summary>
/// Marks endpoints as exempt from ambient scope/role checks (health probes, docs).
/// </summary>
public sealed class SkipEndpointAuthorizationAttribute : Attribute;
