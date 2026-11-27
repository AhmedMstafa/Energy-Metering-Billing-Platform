using EnergyMetering.API.Extensions;
using EnergyMetering.Application.Extensions;
using EnergyMetering.Infrastructure.Extensions;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Structured logging to Console and Seq with ambient correlation context.
builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.Seq(context.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341"));

// Clean Architecture composition root: Application (CQRS) + Infrastructure (persistence/adapters).
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseSerilogRequestLogging();

app.MapOpenApi();
app.MapScalarApiReference(); // Interactive UI at /scalar/v1

app.MapEnergyMeteringEndpoints();

app.Run();

// Exposed for WebApplicationFactory-based integration tests in Phase 8.
public partial class Program;
