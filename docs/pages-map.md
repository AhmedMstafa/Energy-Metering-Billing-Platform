# Energy Metering & Billing Platform — System Capabilities & Actor Flows

## 1. Actor Roles & Permissions Matrix

| Actor | Primary Responsibilities | Key API Operations |
|---|---|---|
| **Field Operator** | Hardware deployment, physical readings, meter registration, commissioning | `RegisterMeter`, `BulkImportMeterRegistrations`, `IngestReadingsBatch` |
| **Metering System** | Automated telemetry ingestion, smart meter head-end AMI integration | `IngestReadingsBatch`, `GetReadingTelemetry` |
| **Billing Admin** | Rate formulation, tariff modeling, periodic invoice generation runs | `CreateTariff`, `SimulateTariffOnMeter`, `RunBillingJob`, `ManageTariffSimulations` |
| **Finance / Settlement** | Bank statement reconciliation, customer payments, ledger settlement | `ImportBankStatement`, `ManualReconciliationMatch`, `GenerateSettlementSummary`, `ExportBillingCsv` |
| **Operations (Ops)** | Anomaly monitoring, reverse flow detection, tampering flags | `DetectNegativeConsumption`, `CorrectReading` |
| **Customer Service** | Inquiries, usage breakdown, simulated estimates | `QueryCustomerConsumption`, `SimulateTariffOnMeter` |
| **Meter Admin** | Meter lifecycle, deactivation, replacement | `DeactivateMeter`, `UploadCalibrationData` |
| **Auditor / Regulatory** | Compliance reporting, change inspection | `ExportRegulatoryReport`, `GetAuditTrailForMeter` |

---

## 2. Core Business Workflows

### 2.1 Reading Ingestion & Rollover Decision
```
Raw Ingest Payload 
       │
       ▼
Is Current Reading >= Previous Reading?
   ├── YES ──► Normal Delta = Current - Previous
   └── NO  ──► Check Rollover Criteria:
                 Is Previous near MaxMeterValue AND Current < (MaxMeterValue * 0.1)?
                 ├── YES ──► Rollover Delta = (MaxMeterValue - Previous) + Current
                 │           Flag `IsRollover = true`
                 └── NO  ──► Flag `NegativeConsumptionAnomaly`
                             Halt automatic billing for this meter
                             Alert Ops
```

### 2.2 Idempotent Billing Run
```
Trigger RunBillingJob(PeriodStart, PeriodEnd, OrgId)
       │
       ▼
Calculate Idempotency Hash: SHA256(OrgId + PeriodStart + PeriodEnd)
       │
       ▼
Does BillingJobExecution exist for Hash?
   ├── YES & Status == COMPLETED ──► Return existing summary (NO duplicate bills)
   ├── YES & Status == RUNNING   ──► Return 409 Conflict / In Progress
   └── NO ──► Create Execution record (Status: Running)
              For each Active Meter:
                1. Gather validated readings within period
                2. Calculate consumption split by TimeBand (Peak, Shoulder, OffPeak)
                3. Apply Active Tariff rates & tier multipliers
                4. Check for prior unadjusted reading corrections (generate adjustment credit/debit)
                5. Save Invoice & InvoiceLineItems atomically
              Mark Execution COMPLETED
```

### 2.3 Bank Statement Reconciliation
```
Bank Statement CSV/JSON Ingestion
       │
       ▼
Iterate Bank Transactions:
   Heuristic 1: Match Invoice Number in transaction narrative (e.g. "INV-202610-001")
   Heuristic 2: Match Customer Id + Exact Open Invoice Balance
   ├── MATCH FOUND ──► Link PaymentReconciliation, Mark AutoMatched, Update Invoice PaidAmount/Status
   └── NO MATCH    ──► Set Status = Unmatched (Queued for ManualReconciliationMatch)
```
