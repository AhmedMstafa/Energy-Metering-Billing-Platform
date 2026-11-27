namespace EnergyMetering.API.Middleware;

/// <summary>
/// Declares the roles allowed to invoke an endpoint. Any listed role grants access.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class EndpointRolesAttribute(params string[] roles) : Attribute
{
    public IReadOnlyList<string> Roles { get; } = roles;
}
