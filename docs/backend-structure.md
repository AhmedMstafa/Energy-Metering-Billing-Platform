# Energy Metering & Billing Platform — Backend Architecture Structure

## 1. Solution Architecture & Strict Dependency Rules

The solution strictly adheres to **Clean Architecture** and uses **ASP.NET Core Minimal APIs**:

```text
                  ┌───────────────────────┐
                  │        Domain         │ (Pure C#, Zero External Dependencies)
                  └───────────────────────┘
                             ▲
                             │
                  ┌───────────────────────┐
                  │      Application      │ (MediatR CQRS, FluentValidation, DTOs)
                  └───────▲───────────▲───┘
                          │           │
         ┌────────────────┴───┐   ┌───┴───────────────────┐
         │   Infrastructure   │   │     API / Host        │ (Minimal APIs ONLY, Endpoints,
         └────────────────────┘   └───────────────────────┘  Scalar OpenAPI, Seq, Middlewares)
```

### Layer Dependency Rules:
1. **Domain**: Pure C#. Contains Entities, Value Objects, Domain Events, Enums, and Domain Exceptions. Has ZERO dependencies on EF Core, ASP.NET Core, or external packages.
2. **Application**: References `Domain` only. Contains MediatR Commands, Queries, Handlers, FluentValidation rules, and abstractions (`IApplicationDbContext`, `ITariffCalculationEngine`, `IIdempotencyService`).
3. **Infrastructure**: References `Application`. Contains EF Core `ApplicationDbContext`, dynamic connection string factory reading `.env` variables (`DB_HOST`, `DB_PORT`, etc.), entity configurations (Fluent API), migrations, background jobs, external service adapters, and CSV export services.
4. **API**: References `Application` and `Infrastructure`. Serves as the Composition Root. **MUST use Minimal APIs exclusively** (`app.MapGroup("/api/v1/energy_conversion")`). **Controllers (`ControllerBase`, `[ApiController]`) are strictly forbidden**. Uses **Scalar UI** (`/scalar/v1`) and **Seq** for structured logging.

---

## 2. Directory & Namespace Structure

```text
src/
├── EnergyMetering.Domain/
│   ├── Common/
│   │   ├── BaseEntity.cs                 # Id, CreatedAt, CreatedBy, UpdatedAt, IsDeleted
│   │   ├── IAggregateRoot.cs
│   │   ├── IDomainEvent.cs
│   │   └── ValueObject.cs
│   ├── Entities/
│   │   ├── Organization.cs               # Multi-tenant boundary
│   │   ├── Meter.cs                      # Aggregate Root: serial, type, dial digits, max value, status
│   │   ├── MeterReading.cs               # Ingested reading, timestamp, kwh, rollover flag, delta kwh
│   │   ├── ReadingCorrection.cs          # Audit log of retroactively adjusted readings
│   │   ├── NegativeConsumptionAnomaly.cs # Flagged reverse/negative consumption incidents
│   │   ├── MeterCalibration.cs           # Offset & multiplier factors
│   │   ├── Tariff.cs                     # Aggregate Root: pricing rules, currency, status
│   │   ├── TariffTimeBand.cs             # Peak, Shoulder, Off-Peak hourly definitions
│   │   ├── TariffTier.cs                 # Consumption thresholds & rate multipliers
│   │   ├── TariffSimulation.cs           # Historical simulation results
│   │   ├── BillingJobExecution.cs        # Idempotent billing run record & metrics
│   │   ├── Invoice.cs                    # Aggregate Root: invoice summary, totals, status
│   │   ├── InvoiceLineItem.cs            # Time band breakdown, adjustments, credit notes
│   │   ├── BankStatement.cs              # Statement batch container
│   │   ├── BankTransaction.cs            # Ingested payment line from bank
│   │   ├── PaymentReconciliation.cs      # Match link between bank transaction and invoice
│   │   ├── WebhookSubscription.cs        # Event subscription
│   │   └── AuditLog.cs                   # Immutable security & domain audit trail
│   ├── Enums/
│   │   ├── MeterType.cs                  # SmartSinglePhase, SmartThreePhase, Analog
│   │   ├── MeterStatus.cs                # Active, Suspended, Deactivated
│   │   ├── TimeBandType.cs               # Peak, Shoulder, OffPeak
│   │   ├── InvoiceStatus.cs              # Draft, Issued, PartiallyPaid, Paid, Cancelled
│   │   ├── BillingJobStatus.cs           # Running, Completed, Failed
│   │   └── ReconciliationStatus.cs       # AutoMatched, ManualMatched, Unmatched
│   └── Exceptions/
│       ├── DomainValidationException.cs
│       ├── NegativeConsumptionException.cs
│       └── MeterRolloverException.cs
│
├── EnergyMetering.Application/
│   ├── Common/
│   │   ├── Behaviors/
│   │   │   ├── ValidationBehavior.cs     # Automatic FluentValidation MediatR pipeline
│   │   │   ├── LoggingBehavior.cs        # Request duration, correlation ID logging
│   │   │   └── TransactionBehavior.cs    # Atomic DB transaction per command
│   │   ├── Interfaces/
│   │   │   ├── IApplicationDbContext.cs  # DbSets abstraction
│   │   │   ├── ITariffEngine.cs          # Time-of-use calculation engine
│   │   │   ├── IBillingService.cs        # Idempotent batch billing generator
│   │   │   ├── IRolloverDetector.cs      # Meter rollover detection algorithm
│   │   │   └── IIdempotencyService.cs    # Idempotency key tracking
│   │   └── Models/
│   │       ├── Result.cs                 # Functional Result<T> pattern
│   │       ├── ApiEnvelope.cs            # Standard request/response envelopes
│   │       └── ProblemDetailsDto.cs
│   └── Features/
│       ├── Meters/                       # RegisterMeter, BulkImport, Deactivate, Telemetry
│       ├── Readings/                     # IngestBatch, CorrectReading, DetectNegative
│       ├── Tariffs/                      # CreateTariff, SimulateTariff, ManageSimulations
│       ├── Billing/                      # RunBillingJob, ExportBillingCsv
│       ├── Reconciliation/               # ImportBankStatement, ManualMatch, Settlement
│       └── Compliance/                   # ExportRegulatoryReport, AuditTrail, Webhooks
│
├── EnergyMetering.Infrastructure/
│   ├── Persistence/
│   │   ├── ApplicationDbContext.cs
│   │   ├── Configurations/              # Fluent API entity configurations
│   │   ├── Interceptors/                # AuditableEntityInterceptor
│   │   └── Migrations/
│   ├── Configuration/
│   │   └── DatabaseConfigurationHelper.cs # Dynamically builds ConnectionString from .env variables
│   ├── Services/
│   │   ├── TariffEngine.cs               # TOU hourly split & tier evaluation
│   │   ├── RolloverDetector.cs           # Rollover vs Negative Anomaly detection
│   │   ├── BillingService.cs             # Idempotent billing run generator
│   │   ├── PaymentMatcher.cs             # Automatic heuristic matching
│   │   └── CsvExportService.cs           # High-performance stream-based CSV exporter
│   └── BackgroundJobs/
│       └── BillingRecurringJob.cs        # Scheduled idempotent billing runs
│
└── EnergyMetering.API/
    ├── Endpoints/                        # Minimal API Endpoint Definitions
    │   ├── MeterEndpoints.cs             # Register, bulk import, deactivate, telemetry
    │   ├── ReadingEndpoints.cs           # Ingest batch, correct, detect negative
    │   ├── TariffEndpoints.cs            # Create tariff, simulate, manage simulations
    │   ├── BillingEndpoints.cs           # Run billing job, export csv
    │   ├── ReconciliationEndpoints.cs    # Bank statement, manual match, settlement
    │   └── ComplianceEndpoints.cs        # Regulatory report, audit trail, webhooks
    ├── Middleware/
    │   ├── ExceptionHandlingMiddleware.cs# RFC 7807 ProblemDetails
    │   ├── IdempotencyMiddleware.cs      # Idempotency-Key validation & caching
    │   └── TenantResolutionMiddleware.cs # Validates organization context
    ├── Extensions/
    │   ├── EndpointRouteBuilderExtensions.cs # app.MapEnergyMeteringEndpoints()
    │   └── ServiceCollectionExtensions.cs    # Clean DI registration
    ├── Program.cs                        # Minimal API Host, Scalar UI, Seq Logging, DI Root
    └── appsettings.json
```

---

## 3. Minimal API Routing & Scalar / Program.cs Pattern

```csharp
var builder = WebApplication.CreateBuilder(args);

// 1. Serilog + Seq Structured Logging
builder.Host.UseSerilog((context, config) =>
{
    config.ReadFrom.Configuration(context.Configuration)
          .Enrich.FromLogContext()
          .WriteTo.Console()
          .WriteTo.Seq(context.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341");
});

// 2. Clean Architecture Layer Registration
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// 3. OpenAPI & Scalar UI
builder.Services.AddOpenApi();

var app = builder.Build();

// 4. Middlewares
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();

// 5. Scalar Interactive API Documentation
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // Accessible at /scalar/v1
}

// 6. Minimal API Route Groups
var apiGroup = app.MapGroup("/api/v1/energy_conversion")
                  .WithTags("Energy Metering & Billing");

apiGroup.MapMeterEndpoints();
apiGroup.MapReadingEndpoints();
apiGroup.MapTariffEndpoints();
apiGroup.MapBillingEndpoints();
apiGroup.MapReconciliationEndpoints();
apiGroup.MapComplianceEndpoints();

app.Run();
```
