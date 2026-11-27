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
- [ ] **4.1 MediatR Pipeline Behaviors**
  - [ ] Implement `ValidationBehavior<TRequest, TResponse>` with FluentValidation.
  - [ ] Implement `LoggingBehavior<TRequest, TResponse>` with Correlation ID.
  - [ ] Implement `TransactionBehavior<TRequest, TResponse>` for atomic DB commits.
- [ ] **4.2 Meter Management Commands & Queries**
  - [ ] `RegisterMeterCommand` + Handler + Validator.
  - [ ] `BulkImportMetersCommand` + Handler (CSV/JSON batch import).
  - [ ] `DeactivateMeterCommand` + Handler (records final reading).
  - [ ] `GetReadingTelemetryQuery` + Handler.
  - [ ] `UploadCalibrationDataCommand` + Handler.
  - [ ] `GetAuditTrailForMeterQuery` + Handler.
- [ ] **4.3 Reading Ingestion & Anomaly Commands**
  - [ ] `IngestReadingsBatchCommand` + Handler (high-throughput batch ingestion, delta computation, rollover detection, anomaly flagging).
  - [ ] `CorrectReadingCommand` + Handler (retroactive correction + credit note trigger).
  - [ ] `DetectNegativeConsumptionQuery` + Handler.
- [ ] **4.4 Tariff Management & Simulation**
  - [ ] `CreateTariffCommand` + Handler.
  - [ ] `SimulateTariffOnMeterCommand` + Handler (computes simulated costs on historical intervals).
  - [ ] `ManageTariffSimulationsCommand` + Handler.
- [ ] **4.5 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 5: Billing Engine & Payment Reconciliation
- [ ] **5.1 Idempotent Billing Engine**
  - [ ] Implement `TimeOfUseCalculationEngine` (splits hourly consumption into Peak, Shoulder, OffPeak and applies tiers).
  - [ ] `RunBillingJobCommand` + Handler:
    - Compute SHA256 idempotency hash for `(OrganizationId, PeriodStart, PeriodEnd)`.
    - Prevent duplicate billing runs if already completed.
    - Generate `Invoice` and itemized `InvoiceLineItems` for each active meter.
- [ ] **5.2 Bank Statement & Payment Reconciliation**
  - [ ] `ImportBankStatementCommand` + Handler (imports transactions, runs auto-matching heuristics).
  - [ ] `ManualReconciliationMatchCommand` + Handler (manual allocation to open invoices).
  - [ ] `GenerateSettlementSummaryQuery` + Handler.
- [ ] **5.3 Reporting & Integration**
  - [ ] `ExportRegulatoryReportQuery` + Handler.
  - [ ] `ExportBillingCsvQuery` + Handler.
  - [ ] `QueryCustomerConsumptionQuery` + Handler.
  - [ ] `SubscribeWebhooksForInvoicesCommand` + Handler.
- [ ] **5.4 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 6: Minimal APIs & Interactive Scalar Documentation (NO Controllers!)
- [ ] **6.1 Minimal API Structure & Route Groups**
  - [ ] Create route group `app.MapGroup("/api/v1/energy_conversion")`.
  - [ ] Implement `MeterEndpoints.Map(group)` (Register, BulkImport, Deactivate, Telemetry, Calibration, Audit).
  - [ ] Implement `ReadingEndpoints.Map(group)` (IngestBatch, CorrectReading, DetectNegative).
  - [ ] Implement `TariffEndpoints.Map(group)` (CreateTariff, Simulate, ManageSimulations).
  - [ ] Implement `BillingEndpoints.Map(group)` (RunBillingJob, ExportBillingCsv).
  - [ ] Implement `ReconciliationEndpoints.Map(group)` (ImportBankStatement, ManualMatch, Settlement).
  - [ ] Implement `ComplianceEndpoints.Map(group)` (RegulatoryReport, CustomerConsumption, Webhooks).
- [ ] **6.2 Middlewares, Scalar UI & Observability**
  - [ ] Implement `ExceptionHandlingMiddleware` (Returns RFC 7807 `ProblemDetails`).
  - [ ] Implement `IdempotencyMiddleware` (Inspects `Idempotency-Key` header).
  - [ ] Configure `Scalar.AspNetCore` (`app.MapScalarApiReference()`) accessible at `/scalar/v1`.
  - [ ] Configure Serilog Seq sink for central structured logging.
- [ ] **6.3 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 7: Docker Containerization & Deployment Readiness
- [ ] **7.1 Docker Configuration**
  - [ ] Multi-stage `Dockerfile` optimized for ASP.NET Core 10 Minimal API.
  - [ ] `docker-compose.yml` with API, PostgreSQL 17, and Seq logging services.
  - [ ] Environment variable mapping from `.env` (individual DB parameters, no hardcoded connection string).
- [ ] **7.2 Health Checks & Observability**
  - [ ] Configure ASP.NET Core Health Checks (`/health/live`, `/health/ready` checking DB connectivity).
  - [ ] Validate Docker build and container startup locally (`docker compose up --build`).
- [ ] **7.3 Automated Git Push Verification**: Run build, mark items `[x]`, commit & push to `origin dev`.

---

## Phase 8: Comprehensive Verification & Automated Testing
- [ ] **8.1 Unit Tests**
  - [ ] Rollover detection unit tests (normal consumption, rollover edge case, negative anomaly).
  - [ ] Time-of-Use tariff calculation engine tests.
  - [ ] Idempotent billing job logic tests.
- [ ] **8.2 Integration Tests**
  - [ ] Test Minimal API endpoints using `WebApplicationFactory`.
  - [ ] Test Ingest readings batch -> Run Billing Job -> Reconcile Payment workflow.
- [ ] **8.3 Final Automated Git Push**: Run all tests, ensure 100% passing, update all checkboxes to `[x]`, and push to `origin dev`.
