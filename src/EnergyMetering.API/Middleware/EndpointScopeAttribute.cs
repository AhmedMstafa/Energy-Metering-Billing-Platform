namespace EnergyMetering.API.Middleware;

/// <summary>
/// Declares the OAuth scope required by an endpoint (documentation and optional enforcement).
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class EndpointScopeAttribute(string scope) : Attribute
{
    public string Scope { get; } = scope;
}
