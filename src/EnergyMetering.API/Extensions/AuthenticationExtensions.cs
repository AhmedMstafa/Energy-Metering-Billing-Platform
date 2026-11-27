using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using EnergyMetering.API.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EnergyMetering.API.Extensions;

/// <summary>
/// Wires OAuth2 Bearer authentication and the two platform scopes.
/// Production requires JWT_KEY; Development can use a header-based test principal.
/// </summary>
public static class AuthenticationExtensions
{
    public const string ReadScope = "energy_conversion.read";
    public const string WriteScope = "energy_conversion.write";

    public static IServiceCollection AddApiAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var jwtKey = configuration["JWT_KEY"] ?? Environment.GetEnvironmentVariable("JWT_KEY");
        var isDevelopment = environment.IsDevelopment();

        if (string.IsNullOrWhiteSpace(jwtKey))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException(
                    "JWT_KEY must be configured through the environment for non-development environments.");
            }

            services.AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                    DevelopmentAuthenticationHandler.SchemeName, _ => { });
        }
        else
        {
            if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
            {
                throw new InvalidOperationException("JWT_KEY must be at least 32 bytes long.");
            }

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = configuration["JWT_ISSUER"] ?? Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "EnergyPlatform",
                        ValidAudience = configuration["JWT_AUDIENCE"] ?? Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "EnergyPlatformClients",
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                        RoleClaimType = ClaimTypes.Role,
                        NameClaimType = "sub"
                    };

                    // OAuth2 often emits one space-delimited scope claim; split it for policy evaluation.
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = context =>
                        {
                            var identity = context.Principal?.Identity as ClaimsIdentity;
                            if (identity is null)
                            {
                                return Task.CompletedTask;
                            }

                            var scopes = identity.Claims
                                .Where(x => x.Type == "scope" || x.Type == "scp")
                                .SelectMany(x => x.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                                .Distinct(StringComparer.Ordinal)
                                .ToList();
                            foreach (var scope in scopes)
                            {
                                identity.AddClaim(new Claim("scope", scope));
                            }

                            return Task.CompletedTask;
                        }
                    };
                });
        }

        services.AddAuthorization(options =>
        {
            options.AddPolicy(ReadScope, policy => policy.RequireClaim("scope", ReadScope));
            options.AddPolicy(WriteScope, policy => policy.RequireClaim("scope", WriteScope));
        });

        return services;
    }
}

/// <summary>
/// Development-only principal sourced from X-Dev-* headers. Never registered without a JWT_KEY in Development.
/// </summary>
public sealed class DevelopmentAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "DevelopmentHeaders";

    public DevelopmentAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(SchemeName);
        var userId = Request.Headers["X-Dev-User"].FirstOrDefault();
        var organizationId = Request.Headers["X-Dev-Organization"].FirstOrDefault();
        var roles = Request.Headers["X-Dev-Roles"].ToString();
        var scopes = Request.Headers["X-Dev-Scopes"].ToString();

        identity.AddClaim(new Claim("sub", string.IsNullOrWhiteSpace(userId) ? "dev-user" : userId));
        identity.AddClaim(new Claim("organization_id", string.IsNullOrWhiteSpace(organizationId) ? "org_1" : organizationId));
        var scopeValues = string.IsNullOrWhiteSpace(scopes)
            ? new[] { AuthenticationExtensions.ReadScope, AuthenticationExtensions.WriteScope }
            : scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var scope in scopeValues)
        {
            identity.AddClaim(new Claim("scope", scope));
        }

        foreach (var role in roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
        }

        if (string.IsNullOrWhiteSpace(roles))
        {
            foreach (var role in new[]
            {
                "FieldOperator", "MeteringSystem", "BillingAdmin", "BillingSystem", "Finance",
                "CustomerService", "Customer", "MeterAdmin", "Ops", "Support", "Engineer",
                "Auditor", "Admin", "Regulatory", "SettlementAdmin", "Integration", "Operator"
            })
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
        }

        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(principal, SchemeName)));
    }
}
