using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Infrastructure.Configuration;
using EnergyMetering.Infrastructure.Persistence;
using EnergyMetering.Infrastructure.Persistence.Interceptors;
using EnergyMetering.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnergyMetering.Infrastructure.Extensions;

/// <summary>
/// Registers EF Core persistence and all infrastructure adapters.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = DatabaseConfigurationHelper.BuildConnectionString(configuration);

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IRolloverDetector, RolloverDetector>();
        services.AddScoped<ITariffEngine, TimeOfUseCalculationEngine>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IPaymentMatcher, PaymentMatcher>();
        services.AddScoped<IIdempotencyService, IdempotencyService>();
        services.AddScoped<ICsvExportService, CsvExportService>();

        return services;
    }
}
