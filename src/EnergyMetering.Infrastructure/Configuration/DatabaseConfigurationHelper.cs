using Microsoft.Extensions.Configuration;
using Npgsql;

namespace EnergyMetering.Infrastructure.Configuration;

/// <summary>
/// Builds the Npgsql connection string from decomposed environment variables.
/// No static connection string is ever stored in appsettings.json.
/// </summary>
public static class DatabaseConfigurationHelper
{
    private static readonly string[] Variables =
        ["DB_HOST", "DB_PORT", "DB_NAME", "DB_USER", "DB_PASSWORD", "DB_SSL_MODE"];

    public static string BuildConnectionString(IConfiguration configuration)
    {
        var values = Variables.ToDictionary(
            name => name,
            name => configuration[name] ?? Environment.GetEnvironmentVariable(name));
        return Build(values);
    }

    public static string BuildConnectionStringFromEnvironment() =>
        Build(Variables.ToDictionary(name => name, Environment.GetEnvironmentVariable));

    private static string Build(IReadOnlyDictionary<string, string?> values)
    {
        var sslMode = SslMode.Prefer;
        if (Enum.TryParse<SslMode>(values["DB_SSL_MODE"], ignoreCase: true, out var parsedSslMode))
        {
            sslMode = parsedSslMode;
        }

        var port = int.TryParse(values["DB_PORT"], out var parsedPort) ? parsedPort : 5432;

        return new NpgsqlConnectionStringBuilder
        {
            Host = values["DB_HOST"] ?? "localhost",
            Port = port,
            Database = values["DB_NAME"] ?? "EnergyMeteringDb",
            Username = values["DB_USER"] ?? "postgres",
            Password = values["DB_PASSWORD"] ?? "postgres123",
            SslMode = sslMode
        }.ConnectionString;
    }
}
