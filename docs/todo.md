# Energy Metering & Billing Platform — Implementation Checklist (TODO)

Use this checklist with your AI coding agent (e.g. OpenCode) to track progress task by task.
Check off items `[x]` as they are completed.

> [!IMPORTANT]
> **AUTOMATED GIT COMMIT & PUSH RULE (MANDATORY)**:
> Whenever you complete ANY sub-task or phase below:
> 1. Run `dotnet build` and `dotnet test` to ensure zero compilation or test errors.
> 2. Mark the sub-task `[x]` in this `docs/todo.md` file.
> 3. Commit: `git add . && git commit -m "<type>(<scope>): <clear description>"`
> 4. Push directly to dev: `git push origin dev`
> 
> **SECURITY NOTICE**: NEVER commit `.env` or secrets. Verify `.env` remains untracked before any push.

---

## Phase 1: Solution Architecture & Minimal API Scaffolding
- [x] **1.1 Clean Architecture Project Setup**
  - [x] Create `EnergyMetering.Domain` class library (`net10.0`).
  - [x] Create `EnergyMetering.Application` class library (`net10.0`).
  - [x] Create `EnergyMetering.Infrastructure` class library (`net10.0`).
  - [x] Setup `EnergyMetering.API` Web project (`net10.0`) configured for **Minimal APIs ONLY**.
  - [x] Establish strict project references (`Domain` <- `Application` <- `Infrastructure` & `API`).
- [x] **1.2 Core Dependencies Installation**
  - [x] Install `MediatR` and `FluentValidation.DependencyInjectionExtensions` in `Application`.
  - [x] Install `Microsoft.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design` in `Infrastructure`.
  - [x] Install `Serilog.AspNetCore`, `Serilog.Sinks.Seq`, `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore` in `API`.
- [x] **1.3 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 2: Domain Layer (Pure C# & Energy Metering Core)
- [x] **2.1 Base Primitives & Exceptions**
  - [x] Implement `BaseEntity` (Id, CreatedAt, CreatedBy, UpdatedAt, IsDeleted).
  - [x] Implement `IAggregateRoot`, `IDomainEvent`, and `ValueObject`.
  - [x] Implement `Result<T>` and Domain Exceptions (`DomainValidationException`, `NegativeConsumptionException`, `MeterRolloverException`).
- [x] **2.2 Domain Entities & Enums**
  - [x] Enums: `MeterType`, `MeterStatus`, `TimeBandType`, `InvoiceStatus`, `BillingJobStatus`, `ReconciliationStatus`.
  - [x] Entities: `Organization`, `Meter`, `MeterReading`, `ReadingCorrection`, `NegativeConsumptionAnomaly`, `MeterCalibration`.
  - [x] Tariff Entities: `Tariff`, `TariffTimeBand`, `TariffTier`, `TariffSimulation`.
  - [x] Billing & Finance Entities: `BillingJobExecution`, `Invoice`, `InvoiceLineItem`, `BankStatement`, `BankTransaction`, `PaymentReconciliation`, `WebhookSubscription`, `AuditLog`.
- [x] **2.3 Rollover & Anomaly Calculation Logic**
  - [x] Implement meter rollover algorithm: `Delta = (MaxMeterValue - Previous) + CurrentReading`.
  - [x] Implement negative consumption detection & validation logic.
- [x] **2.4 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 3: Infrastructure & Persistence Layer (No Static Connection Strings)
- [x] **3.1 Dynamic DB Connection Builder & EF Core Configuration**
  - [x] Implement dynamic connection string builder reading individual `.env` variables (`DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`, `DB_SSL_MODE`) — NO static connection string in `appsettings.json`.
  - [x] Implement `ApplicationDbContext` with `IApplicationDbContext`.
  - [x] Create Fluent API configurations for all entities (enforce `decimal(18,4)` for kWh and currencies, foreign keys, unique indexes).
  - [x] Add `AuditableEntityInterceptor` for automatic timestamps.
- [x] **3.2 Database Migrations & Seeding**
  - [x] Generate Initial EF Core Migration (`InitialEnergyMeteringDb`).
  - [x] Seed initial Organization, Sample Tariffs (Residential TOU, Commercial TOU), Test Meters.
- [x] **3.3 Infrastructure Services**
  - [x] Implement `IdempotencyService` (database-backed cache for `Idempotency-Key` header).
  - [x] Implement `CsvExportService` for streaming high-volume billing CSV exports.
- [x] **3.4 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 4: Application Layer (CQRS & Business Logic)
- [x] **4.1 MediatR Pipeline Behaviors**
  - [x] Implement `ValidationBehavior<TRequest, TResponse>` with FluentValidation.
  - [x] Implement `LoggingBehavior<TRequest, TResponse>` with Correlation ID.
  - [x] Implement `TransactionBehavior<TRequest, TResponse>` for atomic DB commits.
- [x] **4.2 Meter Management Commands & Queries**
  - [x] `RegisterMeterCommand` + Handler + Validator.
  - [x] `BulkImportMetersCommand` + Handler (CSV/JSON batch import).
  - [x] `DeactivateMeterCommand` + Handler (records final reading).
  - [x] `GetReadingTelemetryQuery` + Handler.
  - [x] `UploadCalibrationDataCommand` + Handler.
  - [x] `GetAuditTrailForMeterQuery` + Handler.
- [x] **4.3 Reading Ingestion & Anomaly Commands**
  - [x] `IngestReadingsBatchCommand` + Handler (high-throughput batch ingestion, delta computation, rollover detection, anomaly flagging).
  - [x] `CorrectReadingCommand` + Handler (retroactive correction + credit note trigger).
  - [x] `DetectNegativeConsumptionQuery` + Handler.
- [x] **4.4 Tariff Management & Simulation**
  - [x] `CreateTariffCommand` + Handler.
  - [x] `SimulateTariffOnMeterCommand` + Handler (computes simulated costs on historical intervals).
  - [x] `ManageTariffSimulationsCommand` + Handler.
- [x] **4.5 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 5: Billing Engine & Payment Reconciliation
- [x] **5.1 Idempotent Billing Engine**
  - [x] Implement `TimeOfUseCalculationEngine` (splits hourly consumption into Peak, Shoulder, OffPeak and applies tiers).
  - [x] `RunBillingJobCommand` + Handler:
    - [x] Compute SHA256 idempotency hash for `(OrganizationId, PeriodStart, PeriodEnd)`.
    - [x] Prevent duplicate billing runs if already completed.
    - [x] Generate `Invoice` and itemized `InvoiceLineItems` for each active meter.
- [x] **5.2 Bank Statement & Payment Reconciliation**
  - [x] `ImportBankStatementCommand` + Handler (imports transactions, runs auto-matching heuristics).
  - [x] `ManualReconciliationMatchCommand` + Handler (manual allocation to open invoices).
  - [x] `GenerateSettlementSummaryQuery` + Handler.
- [x] **5.3 Reporting & Integration**
  - [x] `ExportRegulatoryReportQuery` + Handler.
  - [x] `ExportBillingCsvQuery` + Handler.
  - [x] `QueryCustomerConsumptionQuery` + Handler.
  - [x] `SubscribeWebhooksForInvoicesCommand` + Handler.
- [x] **5.4 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 6: Minimal APIs & Interactive Scalar Documentation (NO Controllers!)
- [x] **6.1 Minimal API Structure & Route Groups**
  - [x] Create route group `app.MapGroup("/api/v1/energy_conversion")`.
  - [x] Implement `MeterEndpoints.Map(group)` (Register, BulkImport, Deactivate, Telemetry, Calibration, Audit).
  - [x] Implement `ReadingEndpoints.Map(group)` (IngestBatch, CorrectReading, DetectNegative).
  - [x] Implement `TariffEndpoints.Map(group)` (CreateTariff, Simulate, ManageSimulations).
  - [x] Implement `BillingEndpoints.Map(group)` (RunBillingJob, ExportBillingCsv).
  - [x] Implement `ReconciliationEndpoints.Map(group)` (ImportBankStatement, ManualMatch, Settlement).
  - [x] Implement `ComplianceEndpoints.Map(group)` (RegulatoryReport, CustomerConsumption, Webhooks).
- [x] **6.2 Middlewares, Scalar UI & Observability**
  - [x] Implement `ExceptionHandlingMiddleware` (Returns RFC 7807 `ProblemDetails`).
  - [x] Implement `IdempotencyMiddleware` (Inspects `Idempotency-Key` header).
  - [x] Configure `Scalar.AspNetCore` (`app.MapScalarApiReference()`) accessible at `/scalar/v1`.
  - [x] Configure Serilog Seq sink for central structured logging.
- [x] **6.3 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 7: Docker Containerization & Deployment Readiness
- [x] **7.1 Docker Configuration**
  - [x] Multi-stage `Dockerfile` optimized for ASP.NET Core 10 Minimal API.
  - [x] `docker-compose.yml` with API, PostgreSQL 17, and Seq logging services.
  - [x] Environment variable mapping from `.env` (individual DB parameters, no hardcoded connection string).
- [x] **7.2 Health Checks & Observability**
  - [x] Configure ASP.NET Core Health Checks (`/health/live`, `/health/ready` checking DB connectivity).
  - [x] Validate Docker build and container startup locally (`docker compose up --build`).
- [x] **7.3 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 8: Comprehensive Verification & Automated Testing
- [x] **8.1 Unit Tests**
  - [x] Rollover detection unit tests (normal consumption, rollover edge case, negative anomaly).
  - [x] Time-of-Use tariff calculation engine tests.
  - [x] Idempotent billing job logic tests.
- [x] **8.2 Integration Tests**
  - [x] Test Minimal API endpoints using `WebApplicationFactory`.
  - [x] Test Ingest readings batch -> Run Billing Job -> Reconcile Payment workflow.
- [x] **8.3 Final Automated Git Push**: Run all tests, ensure 100% passing, update all checkboxes to `[x]`, and push to `origin dev`.
