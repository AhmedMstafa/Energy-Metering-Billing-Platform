using EnergyMetering.API;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnergyMetering.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real Minimal API pipeline with an isolated EF Core in-memory store.
/// </summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public string DatabaseName { get; } = $"energy_it_{Guid.NewGuid():N}";

    public TestWebApplicationFactory()
    {
        // Force the development header principal so tests do not depend on machine-level JWT configuration.
        Environment.SetEnvironmentVariable("JWT_KEY", string.Empty);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT_KEY"] = string.Empty,
                ["Seq:ServerUrl"] = "http://localhost:5341"
            }));

        builder.ConfigureTestServices(services =>
        {
            // Remove the production Npgsql provider and its DbContext options configuration;
            // leaving both providers registered makes EF Core refuse to resolve a context.
            foreach (var descriptor in services.ToList())
            {
                var serviceAssembly = descriptor.ServiceType.Assembly.GetName().Name;
                var implementationAssembly = descriptor.ImplementationType?.Assembly.GetName().Name;
                var isNpgsqlProvider =
                    serviceAssembly?.StartsWith("Npgsql", StringComparison.Ordinal) == true ||
                    implementationAssembly?.StartsWith("Npgsql", StringComparison.Ordinal) == true;
                var isContextOptions =
                    descriptor.ServiceType == typeof(DbContextOptions) ||
                    descriptor.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                    (descriptor.ServiceType.IsGenericType &&
                     descriptor.ServiceType.GetGenericTypeDefinition() == typeof(IDbContextOptionsConfiguration<>) &&
                     descriptor.ServiceType.GenericTypeArguments.Contains(typeof(ApplicationDbContext)));

                if (isNpgsqlProvider || isContextOptions)
                {
                    services.Remove(descriptor);
                }
            }

            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<IApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options => options
                .UseInMemoryDatabase(DatabaseName)
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        });
    }

    public void Seed(Action<ApplicationDbContext> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.EnsureCreated();
        action(db);
        db.SaveChanges();
    }

    public T Query<T>(Func<ApplicationDbContext, T> query)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.EnsureCreated();
        return query(db);
    }
}
