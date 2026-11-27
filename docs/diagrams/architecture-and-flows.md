# Energy Metering & Billing Platform — Architecture & Sequence Diagrams

## 1. Clean Architecture System Boundaries

```mermaid
graph TD
    Client["Client / AMI Head-End / Postman / UI"] -->|"HTTP / REST (JSON)"| API["EnergyMetering.API (Minimal APIs Only)"]
    
    subgraph Core ["Application & Domain Core"]
        API -->|"MediatR Request"| App["EnergyMetering.Application (CQRS Commands / Queries)"]
        App -->|"Validates via"| FV["FluentValidation Pipeline"]
        App -->|"Business Rules & Aggregates"| Domain["EnergyMetering.Domain (Entities, Value Objects, Events)"]
    end
    
    subgraph Infra ["Infrastructure & Persistence"]
        App -->|"IApplicationDbContext"| EF["EnergyMetering.Infrastructure (EF Core DbContext)"]
        EF -->|"Queries & Transactions"| DB[("PostgreSQL / SQL Server")]
        App -->|"Idempotency Check"| Idemp["Idempotency Service / Cache"]
        App -->|"Background Scheduling"| Job["Quartz / BackgroundService Billing Job"]
    end
```

---

## 2. Reading Ingestion, Rollover & Anomaly Detection Flow

```mermaid
sequenceDiagram
    autonumber
    actor AMI as Smart Meter / Field Operator
    participant API as Minimal API (/ingest-readings-batch)
    participant MediatR as MediatR Handler
    participant Engine as Rollover & Anomaly Engine
    participant DB as Database (EF Core)

    AMI->>API: POST /api/v1/energy_conversion/ingest-readings-batch (Readings Batch)
    API->>MediatR: Send IngestReadingsBatchCommand
    MediatR->>DB: Fetch Last Verified Reading for Meter
    
    alt CurrentValue >= PreviousValue
        MediatR->>Engine: Calculate normal consumption (Delta = Current - Prev)
        Engine-->>MediatR: Normal Delta (kWh)
    else CurrentValue < PreviousValue
        MediatR->>Engine: Test Dial Rollover (MaxMeterValue - Prev + Current)
        alt Valid Rollover Criteria Met
            Engine-->>MediatR: Rollover Delta (kWh), IsRollover = true
        else Invalid Drop (Negative Reading)
            Engine-->>MediatR: Anomaly Flagged
            MediatR->>DB: Record NegativeConsumptionAnomaly (Audit status: Pending)
        end
    end
    
    MediatR->>DB: SaveChangesAsync() (Readings + Anomalies)
    MediatR-->>API: Batch Result (Accepted, Rollovers, Anomalies)
    API-->>AMI: 200 OK Response Envelope
```

---

## 3. Idempotent Billing Engine Flow

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Billing Admin / Scheduler
    participant API as Minimal API (/run-billing-job)
    participant Handler as RunBillingJobCommandHandler
    participant Engine as TOU Tariff Calculation Engine
    participant DB as Database (EF Core)

    Admin->>API: POST /api/v1/energy_conversion/run-billing-job (PeriodStart, PeriodEnd, OrgId)
    API->>Handler: Send RunBillingJobCommand
    Handler->>DB: Query BillingJobExecutions by SHA256(OrgId, PeriodStart, PeriodEnd)
    
    alt Job Already Completed
        DB-->>Handler: Existing Completed Execution Record
        Handler-->>API: Return existing Invoice Summary (Idempotent Guard - No duplicates!)
        API-->>Admin: 200 OK (InvoicesSkippedAlreadyBilled)
    else First Execution
        Handler->>DB: Insert BillingJobExecution (Status: Running)
        Handler->>DB: Load Active Meters with Readings in Period
        loop Each Meter
            Handler->>Engine: Calculate TOU charges (Peak, Shoulder, OffPeak, Tiers)
            Engine-->>Handler: Itemized Line Items & SubTotal
            Handler->>DB: Create Invoice + InvoiceLineItems
        end
        Handler->>DB: Update BillingJobExecution (Status: Completed)
        Handler-->>API: Execution Result Summary
        API-->>Admin: 200 OK (InvoicesGenerated Count, Total Amount)
    end
```

---

## 4. Retroactive Reading Correction & Invoice Reconciliation Flow

```mermaid
sequenceDiagram
    autonumber
    actor Ops as Operator
    participant API as Minimal API (/correct-reading)
    participant Handler as CorrectReadingCommandHandler
    participant DB as Database (EF Core)

    Ops->>API: POST /api/v1/energy_conversion/correct-reading (ReadingId, NewValue, AuditReason)
    API->>Handler: Send CorrectReadingCommand
    Handler->>DB: Fetch Reading & Check associated Invoices
    Handler->>DB: Record ReadingCorrection entry with audit justification
    Handler->>DB: Update Reading RawValue & DeltaKwh (IsCorrected = true)
    
    alt Invoiced Period Affected
        Handler->>DB: Create Adjustment Line Item (Credit/Debit Note on Customer Account)
    end
    
    Handler->>DB: Commit Atomic Transaction
    Handler-->>API: Correction Confirmation + Adjustment Details
    API-->>Ops: 200 OK Response
```
