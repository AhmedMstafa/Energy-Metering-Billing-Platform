using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnergyMetering.Infrastructure.Extensions;

/// <summary>
/// Registers the Infrastructure layer in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Phase 3 adds the EF Core DbContext, the dynamic Npgsql connection builder,
        // entity configurations, interceptors, idempotency store and background jobs.
        return services;
    }
}
