using EnergyMetering.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnergyMetering.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef` never needs a live database or static connection string.
/// </summary>
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(DatabaseConfigurationHelper.BuildConnectionStringFromEnvironment())
            .Options;

        return new ApplicationDbContext(options);
    }
}
