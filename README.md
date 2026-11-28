# Energy Metering & Billing Platform ⚡

[![Build & Test](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20%2F%20DDD%20%2F%20CQRS-blue)](docs/backend-structure.md)
[![Database](https://img.shields.io/badge/Database-PostgreSQL%20%2F%20Neon-336791?logo=postgresql&logoColor=white)](docs/db-schema.md)
[![API](https://img.shields.io/badge/API-ASP.NET%20Core%20Minimal%20APIs-success)](docs/api-routes.md)
[![API Docs](https://img.shields.io/badge/Docs-Scalar%20OpenAPI-black)](http://localhost:5000/scalar/v1)
[![Observability](https://img.shields.io/badge/Observability-Serilog%20%2B%20Seq-brightgreen)](http://localhost:5341)
[![Docker](https://img.shields.io/badge/Docker-Ready-2496ED?logo=docker&logoColor=white)](Dockerfile)

An enterprise-grade, high-throughput smart grid energy conversion and billing engine built with **C# (.NET 10)**, **ASP.NET Core Minimal APIs**, **Entity Framework Core**, and **PostgreSQL (Neon Cloud)**.

Designed for utility providers, smart cities, and distributed microgrids, this platform handles complex physical metering challenges, dynamic Time-of-Use (TOU) tariffs, strictly idempotent batch billing, retroactive reading corrections, and automated bank statement reconciliation.

---

## 📑 Table of Contents
- [Key Business & Domain Features](#-key-business--domain-features)
- [System Architecture](#-system-architecture)
- [Tech Stack](#-tech-stack)
- [Core Business Modules](#-core-business-modules)
- [API Documentation (Scalar UI)](#-api-documentation-scalar-ui)
- [Getting Started & Local Setup](#-getting-started--local-setup)
- [Docker Deployment](#-docker-deployment)
- [Automated Testing](#-automated-testing)
- [Security & Environment Variables](#-security--environment-variables)
- [Future Roadmap](#-future-roadmap)

---

## ⚡ Key Business & Domain Features

1. **Meter Dial Rollover Detection**:
   - Handles physical register overflow (e.g., $99,999 \to 00,004$) seamlessly without false negative spikes:
     $$\text{Consumption} = (\text{MaxMeterValue} - \text{PreviousReading}) + \text{CurrentReading}$$
   - Automatically tags verified rollover readings (`IsRollover = true`).

2. **Negative Consumption Anomaly & Tampering Detection**:
   - Detects abnormal reverse consumption drops that lack approved solar net-metering flags.
   - Halts automatic billing for the compromised meter, emits security audit trails, and flags records in `NegativeConsumptionAnomalies` for field investigation.

3. **Time-of-Use (TOU) & Multi-Tier Pricing Engine**:
   - Slices continuous hourly meter readings into **Peak**, **Shoulder**, and **Off-Peak** intervals.
   - Applies consumption tier brackets (e.g., Tier 1: 0–1,000 kWh, Tier 2: >1,000 kWh).
   - Features a **Simulation Engine** allowing billing admins to test hypothetical tariff scenarios against historical usage without mutating ledger records.

4. **Strictly Idempotent Billing Engine**:
   - Generates periodic utility invoices safely in batches.
   - Guards against server crashes and duplicate batch executions via SHA-256 idempotency hashing on `(OrganizationId, PeriodStart, PeriodEnd)` — never charges a customer twice for the same billing cycle.

5. **Retroactive Reading Corrections with Audit Line Items**:
   - Corrects erroneous historical readings with mandatory audit justification (`ReadingCorrections`).
   - Automatically issues non-destructive **Adjustment Credit/Debit Notes** to reconcile already issued or paid invoices according to international accounting standards.

6. **Automated Bank Statement Reconciliation**:
   - Ingests bank statements (`BankTransactions`) and runs heuristic matching on narrative reference codes, customer IDs, and exact amounts.
   - Queues unmatched or partial payments for human supervisor review (`ManualReconciliationMatch`).

---

## 🏗 System Architecture

The solution strictly adheres to **Clean Architecture**, **CQRS (MediatR)**, and **Domain-Driven Design (DDD)** principles:

```
                  ┌───────────────────────┐
                  │  EnergyMetering.Domain│ (Pure C#, Zero External NuGets, Aggregates, Events)
                  └───────────────────────┘
                             ▲
                             │
                  ┌───────────────────────┐
                  │EnergyMetering.App     │ (MediatR CQRS, FluentValidation, DTOs, Behaviors)
                  └───────▲───────────▲───┘
                          │           │
         ┌────────────────┴───┐   ┌───┴───────────────────┐
         │EnergyMetering.Infra│   │  EnergyMetering.API   │ (Minimal APIs ONLY, Scalar OpenAPI,
         └────────────────────┘   └───────────────────────┘  Seq Logging, Auth & Idempotency)
```

- **Domain (`src/EnergyMetering.Domain`)**: Entities (`Meter`, `MeterReading`, `Tariff`, `Invoice`, `BankStatement`), Enums, Domain Exceptions, and Value Objects. Zero dependencies on EF Core or ASP.NET Core.
- **Application (`src/EnergyMetering.Application`)**: MediatR Commands & Queries, validation pipeline behaviors (`ValidationBehavior`, `LoggingBehavior`, `TransactionBehavior`).
- **Infrastructure (`src/EnergyMetering.Infrastructure`)**: EF Core DbContext, PostgreSQL (Neon) persistence, Npgsql dynamic connection factory, billing calculation algorithms.
- **API (`src/EnergyMetering.API`)**: **Minimal APIs ONLY** (`app.MapGroup("/api/v1/energy_conversion")`). **No MVC Controllers**.

---

## 🛠 Tech Stack

| Component | Technology |
|---|---|
| **Framework** | .NET 10 (C# 14 / ASP.NET Core) |
| **API Architecture** | Minimal APIs with Route Groups (No Controllers) |
| **CQRS & Mediation** | MediatR 15.0 |
| **Validation** | FluentValidation |
| **ORM & Database** | Entity Framework Core 10.0 + PostgreSQL / Neon Cloud |
| **API Documentation** | Scalar.AspNetCore + Microsoft.AspNetCore.OpenApi |
| **Logging & Tracing** | Serilog + Seq |
| **Containerization** | Docker (Multi-stage non-root) + Docker Compose |
| **Testing** | xUnit, FluentAssertions, WebApplicationFactory |

---

## 🌐 API Documentation (Scalar UI)

Interactive modern API documentation is generated using **Scalar** (accessible in development at `/scalar/v1`):

```text
http://localhost:5000/scalar/v1
```

### The 20 Production Endpoints:
| Category | Endpoint | Method | Role |
|---|---|---|---|
| **Meters** | `/api/v1/energy_conversion/register-meter` | `POST` | `FieldOperator`, `MeterAdmin` |
| **Meters** | `/api/v1/energy_conversion/bulk-import-meter-registrations` | `POST` | `FieldOperator` |
| **Meters** | `/api/v1/energy_conversion/deactivate-meter` | `POST` | `MeterAdmin` |
| **Meters** | `/api/v1/energy_conversion/get-reading-telemetry` | `POST` | `Support`, `Engineer` |
| **Meters** | `/api/v1/energy_conversion/upload-calibration-data` | `POST` | `Engineer` |
| **Meters** | `/api/v1/energy_conversion/get-audit-trail-for-meter` | `POST` | `Auditor`, `Admin` |
| **Readings** | `/api/v1/energy_conversion/ingest-readings-batch` | `POST` | `MeteringSystem` |
| **Readings** | `/api/v1/energy_conversion/correct-reading` | `POST` | `Operator` |
| **Readings** | `/api/v1/energy_conversion/detect-negative-consumption` | `POST` | `Ops`, `Support` |
| **Tariffs** | `/api/v1/energy_conversion/create-tariff` | `POST` | `BillingAdmin` |
| **Tariffs** | `/api/v1/energy_conversion/simulate-tariff-on-meter` | `POST` | `BillingAdmin` |
| **Tariffs** | `/api/v1/energy_conversion/manage-tariff-simulations` | `POST` | `BillingAdmin` |
| **Billing** | `/api/v1/energy_conversion/run-billing-job` | `POST` | `BillingSystem` |
| **Billing** | `/api/v1/energy_conversion/export-billing-CSV` | `POST` | `Finance`, `Operator` |
| **Billing** | `/api/v1/energy_conversion/generate-settlement-summary` | `POST` | `Finance` |
| **Reconciliation** | `/api/v1/energy_conversion/import-bank-statement-for-reconciliation` | `POST` | `Finance` |
| **Reconciliation** | `/api/v1/energy_conversion/manual-reconciliation-match` | `POST` | `Finance`, `Operator` |
| **Compliance** | `/api/v1/energy_conversion/export-regulatory-report` | `POST` | `Regulatory` |
| **Customer** | `/api/v1/energy_conversion/query-customer-consumption` | `POST` | `CustomerService` |
| **Integration** | `/api/v1/energy_conversion/subscribe-webhooks-for-invoices` | `POST` | `Integration` |

---

## 🚀 Getting Started & Local Setup

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/) (or free account on [Neon.tech](https://neon.tech))
- [Docker Desktop](https://www.docker.com/) (optional)

### 1. Clone the Repository
```bash
git clone https://github.com/AhmedMstafa/Energy-Metering-Billing-Platform.git
cd Energy-Metering-Billing-Platform
```

### 2. Configure Environment Variables
Copy the template file to `.env`:
```bash
cp .env.example .env
```
Update your credentials in `.env` (PostgreSQL host, user, password, and JWT key).

### 3. Run Database Migrations
```bash
dotnet ef database update --project src/EnergyMetering.Infrastructure --startup-project src/EnergyMetering.API
```

### 4. Build and Run
```bash
dotnet run --project src/EnergyMetering.API
```

Visit the interactive Scalar documentation:
👉 `http://localhost:5000/scalar/v1`

Health Check endpoints:
👉 Live: `http://localhost:5000/health/live`  
👉 Ready: `http://localhost:5000/health/ready`

---

## 🐳 Docker Deployment

The system is fully containerized using a multi-stage, rootless Dockerfile.

### Run with Docker Compose (API + PostgreSQL + Seq)
```bash
docker compose up --build -d
```

- **API**: `http://localhost:5000`
- **Scalar UI**: `http://localhost:5000/scalar/v1`
- **Seq Log Dashboard**: `http://localhost:5341`

---

## 🧪 Automated Testing

The platform maintains a comprehensive test suite covering core domain algorithms, rollover edge cases, time-of-use calculations, and Minimal API integration tests:

```bash
dotnet test
```

**Results:**
- `EnergyMetering.UnitTests`: 22/22 Tests Passed ✅
- `EnergyMetering.IntegrationTests`: 6/6 Tests Passed ✅

---

## 🔒 Security & Environment Variables

- **Zero Secret Commits**: The `.env` file is strictly ignored by Git and never committed to version control.
- **Decomposed Database Configuration**: No static connection string is stored in `appsettings.json`. Credentials (`DB_HOST`, `DB_PORT`, `DB_USER`, `DB_PASSWORD`, `DB_SSL_MODE`) are injected dynamically via environment variables.
- **Role-Based Access Control (RBAC)**: All endpoints validate token claims against role definitions (`FieldOperator`, `BillingAdmin`, `Finance`, `Auditor`, etc.).
- **Idempotency Enforcement**: Mutating financial endpoints require the `Idempotency-Key` header to prevent network-induced duplicate charges.

---

## 🗺 Future Roadmap
Detailed in [docs/future-roadmap.md](docs/future-roadmap.md):
- **Q1**: High-throughput MQTT / CoAP real-time streaming telemetry (>50,000 readings/sec) with TimescaleDB time-series storage.
- **Q2**: Machine learning-based anomaly scoring for electricity theft and grid tampering detection.
- **Q3**: Dynamic Real-Time Pricing (RTP) and automated peak-shaving demand response credits.
- **Q4**: Decentralized solar PV bidirectional net-metering and self-healing RF mesh meter networks.

---

## 📄 License
This project is licensed under the MIT License.
