# AGENTS.md — Project Rules (Energy Metering & Billing Platform)

## 0) Project Facts & Stack
- **System**: Energy Metering & Billing Platform
- **Domain**: Smart Electricity Metering, Time-of-Use (TOU) Tariffs, Rollover Detection, Idempotent Billing Engine, Retroactive Reading Corrections, Payment Reconciliation.
- **Stack**: C# (.NET 10 / ASP.NET Core), Entity Framework Core, PostgreSQL / SQL Server.
- **Architecture**: Clean Architecture + CQRS (MediatR) + Domain-Driven Design (DDD).
- **API Style**: **Minimal APIs ONLY** (Use `app.MapGroup` / Endpoint extension classes). **NEVER use Controllers (`[ApiController]`)**.
- **API Documentation**: **Scalar.AspNetCore** (`/scalar/v1`) and OpenAPI (`Microsoft.AspNetCore.OpenApi`).
- **Observability**: **Serilog + Seq** (`http://localhost:5341`) for structured logging and correlation ID tracing.
- **Containerization**: Dockerfile (multi-stage) and Docker Compose (API + PostgreSQL + Seq) ready for deployment.
- **Testing**: xUnit, FluentAssertions, Moq, Testcontainers / InMemory.
- **Commands**:
  - Build: `dotnet build`
  - Run: `dotnet run --project src/EnergyMetering.API` (or root project)
  - Test: `dotnet test`
- **Docs Reference**: Always follow `docs/` (`docs/api-routes.md`, `docs/backend-structure.md`, `docs/db-schema.md`, `docs/todo.md`, `docs/future-roadmap.md`).

---

## 1) Security, Environment Variables & Git Secrets Rule (STRICT - MUST FOLLOW)

### 1.1 NEVER COMMIT SECRETS OR `.env` TO GIT/GITHUB
- **CRITICAL**: The `.env` file contains sensitive local credentials and **MUST NEVER be committed or pushed to Git / GitHub**.
- It is strictly listed in `.gitignore` and `.dockerignore`.
- Always provide sanitized placeholders in `.env.example` only.
- Never hardcode passwords, secret keys, or database credentials inside C# code or `appsettings.json`.

### 1.2 No Static Connection Strings (Decomposed Environment Configuration)
- **DO NOT** rely on a static hardcoded `ConnectionStrings:DefaultConnection` in `appsettings.json`.
- The application must read decomposed environment variables:
  - `DB_HOST` (e.g. `localhost` or `energy-db`)
  - `DB_PORT` (e.g. `5432`)
  - `DB_NAME` (e.g. `EnergyMeteringDb`)
  - `DB_USER` (e.g. `postgres`)
  - `DB_PASSWORD` (e.g. `postgres123`)
  - `DB_SSL_MODE` (e.g. `Prefer`)
- In `DependencyInjection`, dynamically construct the connection string using `NpgsqlConnectionStringBuilder` (or `SqlConnectionStringBuilder`):
  ```csharp
  var connectionString = new NpgsqlConnectionStringBuilder
  {
      Host = configuration["DB_HOST"] ?? "localhost",
      Port = int.TryParse(configuration["DB_PORT"], out var port) ? port : 5432,
      Database = configuration["DB_NAME"] ?? "EnergyMeteringDb",
      Username = configuration["DB_USER"] ?? "postgres",
      Password = configuration["DB_PASSWORD"] ?? "postgres123",
      SslMode = Enum.TryParse<SslMode>(configuration["DB_SSL_MODE"], true, out var ssl) ? ssl : SslMode.Prefer
  }.ConnectionString;
  ```

---

## 2) Energy Metering & Billing Critical Domain Rules (MUST FOLLOW)

### 2.1 Precision & Unit Standards
- Always use `decimal` (e.g. `decimal(18,4)` in DB) for:
  - Energy readings & consumption in Kilowatt-hours (kWh) and Megawatt-hours (MWh).
  - Currency amounts, tariff rates, taxes, and invoice line items.
- **NEVER** use `float` or `double` for consumption or monetary calculations.
- Use standard financial rounding: `MidpointRounding.ToEven` (Banker's rounding).

### 2.2 Meter Rollover Handling
- Electricity meters have a maximum register limit (e.g., 5 or 6 digits, e.g. 99,999 or 999,999).
- When `CurrentReading < PreviousReading`:
  - Verify whether it is a valid meter rollover:
    $$\text{Consumption} = (\text{MaxMeterValue} - \text{PreviousReading}) + \text{CurrentReading}$$
  - If the rollover is detected within the meter's rollover threshold (e.g., dial capacity), calculate consumption accurately and flag reading with `IsRollover = true`.
  - If reading drops unexpectedly without rollover criteria, flag as **Negative Consumption Anomaly** for ops investigation.

### 2.3 Negative Consumption & Anomaly Detection
- Negative consumption is physically invalid unless explicitly bidirectional (solar feed-in).
- Any unapproved negative or irregular consumption reading MUST trigger an anomaly record (`NegativeConsumptionAnomalies`), alert Ops, and halt automatic invoice generation for that specific meter until cleared.

### 2.4 Time-of-Use (TOU) Tariffs & Multi-Tier Pricing
- Tariffs support multiple time bands (Peak, Shoulder, Off-Peak) and consumption tiers (e.g., Tier 1: 0-100 kWh, Tier 2: 101-300 kWh, etc.).
- Reading consumption must be split into correct hourly/daily time slices before applying tariff rates.
- Simulation engine (`SimulateTariffOnMeter`) must compute hypothetical invoices on historical intervals without mutating live invoice records.

### 2.5 Idempotent Billing Job
- Periodic billing runs (monthly, bi-weekly) MUST be strictly **idempotent**:
  - Enforce `Idempotency-Key` or a unique composite constraint `(MeterId, BillingPeriodStart, BillingPeriodEnd)`.
  - Re-running the billing job for an already billed period must detect existing invoices and return them without double-billing or duplicate line items.

### 2.6 Retroactive Reading Corrections & Invoice Impact
- When an operator corrects a historical meter reading (`CorrectReading`):
  - The previous reading is archived with audit justification (`ReadingCorrections`).
  - The system recalculates affected billing periods.
  - If an invoice was already issued and paid/unpaid, the system issues an **Adjustment Credit/Debit Note** (reconciliation line item) rather than destructively deleting the previous invoice.

### 2.7 Payment Reconciliation
- Ingested bank statements (`BankTransactions`) must be matched to outstanding invoices:
  - Automatic match by exact Reference Code, Customer Code, and Amount.
  - When heuristics fail or partial payments occur, create an unallocated transaction record requiring `ManualReconciliationMatch`.

---

## 3) Architecture & Layer Boundaries

```text
src/
  ├── EnergyMetering.Domain/         # Pure C#, Zero External NuGets, Entities, ValueObjects, Events
  ├── EnergyMetering.Application/    # MediatR CQRS, FluentValidation, DTOs, Interfaces
  ├── EnergyMetering.Infrastructure/ # EF Core, DbContext, Migrations, Time-of-Use, Background Jobs
  └── EnergyMetering.API/            # Minimal APIs ONLY (Route Groups), Middlewares, Scalar OpenAPI, DI Root
```

- **Domain**: Pure C#. Contains `Meter`, `MeterReading`, `Tariff`, `Invoice`, `BankTransaction`, etc. No dependency on EF Core or ASP.NET Core.
- **Application**: CQRS Commands, Queries, MediatR Handlers, Validators, and Service Interfaces.
- **Infrastructure**: EF Core DbContext, dynamic connection builder from `.env`, PostgreSQL / SQL Server configuration, Idempotency store, Background services.
- **API**: **Minimal APIs ONLY**. Group endpoints with `app.MapGroup("/api/v1/energy_conversion")`. Use static endpoint mapping classes (e.g. `MeterEndpoints.Map(group)`). **NO MVC CONTROLLERS**. Use **Scalar UI** (`/scalar/v1`) for modern API visualization.

---

## 4) Minimal API Guidelines & Error Handling
- Use Minimal API route groups:
  ```csharp
  var group = app.MapGroup("/api/v1/energy_conversion")
                 .WithTags("Energy Metering");
  ```
- Use TypedResults: `TypedResults.Ok(...)`, `TypedResults.Created(...)`, `TypedResults.Problem(...)`, `TypedResults.NotFound(...)`.
- Validate payloads with FluentValidation filters or MediatR validation pipeline behavior.
- Error handling must return RFC 7807 `ProblemDetails` with field-level errors and standardized status codes (`400`, `401`, `403`, `404`, `409`, `500`).
- Enforce `Idempotency-Key` header on all mutating POST endpoints.

---

## 5) Security & Multi-Tenancy (RBAC)
- Multi-tenancy: Every request must validate `organizationId` matching user's claims context.
- Required Bearer Token scope: `energy_conversion.write` (mutations) and `energy_conversion.read` (queries).
- Supported Roles: `FieldOperator`, `MeteringSystem`, `BillingAdmin`, `Finance`, `CustomerService`, `MeterAdmin`, `Ops`, `Support`, `Engineer`, `Auditor`.

---

## 6) Automated Git Commit & Push Rule (MANDATORY)

Whenever you complete ANY sub-task, feature, or phase from `docs/todo.md`:
1. **Verification**: Run `dotnet build` and `dotnet test` — NEVER commit broken or non-compiling code.
2. **Update Checklist**: Mark the completed item as `[x]` in `docs/todo.md`.
3. **Commit**: Stage and commit changes using Conventional Commits:
   ```bash
   git add .
   git commit -m "<type>(<scope>): <clear description of completed task>"
   ```
   *(Examples: `feat(domain): implement meter rollover and consumption calculations`, `feat(api): implement minimal api for meter registration`)*
4. **Push**: Automatically push to the `dev` branch:
   ```bash
   git push origin dev
   ```
5. Never leave uncommitted or unpushed work at the end of a completed task.

---

## 7) AI Agents & Skills Triggers
| Trigger | Read & follow |
|---|---|
| Starting a new feature | `.ai/skills/feature-scaffolding.md` |
| Before saying a task is done | `.ai/skills/code-review.md` |
| Branch / commit / PR | `.ai/skills/git-pr.md` |
| Bug, crash, failing test | `.ai/agents/debugger.md` |
| Need a deeper independent review | `.ai/agents/code-reviewer.md` |
| Code changed without tests | `.ai/agents/test-writer.md` |
| Database schema modification | `docs/db-schema.md` |
