# Energy Metering & Billing Platform — API Routes Specification

All endpoints are built using **ASP.NET Core Minimal APIs** with Route Groups under:
Base Path: `/api/v1/energy_conversion`
Format: JSON (`application/json`)
Authorization: OAuth2 Bearer token (Scope: `energy_conversion.write` or `energy_conversion.read`)
Architecture: Handled via MediatR CQRS Commands & Queries.

---

## Standard Headers
- `Authorization: Bearer <jwt-token>`
- `Idempotency-Key: <unique-guid-or-string>` (Mandatory on all mutating operations)
- `X-Correlation-Id: <uuid>` (Optional, auto-generated if missing)

## Standard Envelope Schema
### Request Envelope
```json
{
  "organizationId": "string (required, e.g. 'org_1')",
  "requesterId": "string (required, e.g. 'user_123')",
  "timestamp": "string ($date-time, e.g. '2026-11-28T10:00:00Z')",
  "data": { ... }
}
```

### Response Envelope
```json
{
  "id": "string (e.g. 'ene_1001')",
  "status": "SUCCESS | FAILED | PENDING",
  "processedAt": "string ($date-time)",
  "details": { ... }
}
```

---

## 1. Register Meter
- **Route:** `POST /api/v1/energy_conversion/register-meter`
- **Minimal API Mapping:** `group.MapPost("/register-meter", HandleRegisterMeter).WithName("RegisterMeter")`
- **Role:** `FieldOperator`, `MeterAdmin`
- **Purpose:** Onboard a new smart or standard electricity meter with technical specifications.
- **Request Data Payload:**
  ```json
  {
    "serialNumber": "EM-2026-9812",
    "meterType": "SmartThreePhase",
    "dialDigits": 6,
    "maxMeterValue": 999999.0000,
    "installationDate": "2026-11-01T00:00:00Z",
    "customerId": "cust_8821",
    "tariffId": "tar_residential_tou",
    "location": {
      "address": "124 Energy Street, Cairo",
      "latitude": 30.0444,
      "longitude": 31.2357
    }
  }
  ```
- **Response Details:**
  ```json
  {
    "meterId": "mtr_55410",
    "serialNumber": "EM-2026-9812",
    "status": "Active",
    "registeredAt": "2026-11-28T00:15:00Z"
  }
  ```

---

## 2. Bulk Import Meter Registrations
- **Route:** `POST /api/v1/energy_conversion/bulk-import-meter-registrations`
- **Role:** `FieldOperator`, `MeterAdmin`
- **Purpose:** Bulk onboard meters via JSON array or CSV payload.
- **Request Data Payload:**
  ```json
  {
    "batchReference": "BATCH-NOV-01",
    "meters": [
      {
        "serialNumber": "EM-2026-001",
        "meterType": "SmartSinglePhase",
        "dialDigits": 5,
        "maxMeterValue": 99999.0000,
        "customerId": "cust_101",
        "tariffId": "tar_basic"
      }
    ]
  }
  ```
- **Response Details:**
  ```json
  {
    "batchId": "btch_9021",
    "totalCount": 150,
    "importedCount": 149,
    "failedCount": 1,
    "errors": [
      { "serialNumber": "EM-2026-042", "reason": "Duplicate serial number already exists" }
    ]
  }
  ```

---

## 3. Ingest Readings Batch
- **Route:** `POST /api/v1/energy_conversion/ingest-readings-batch`
- **Role:** `MeteringSystem`, `FieldOperator`
- **Purpose:** Ingest consumption readings, automatically compute delta consumption, and detect meter rollover or negative consumption anomalies.
- **Request Data Payload:**
  ```json
  {
    "batchId": "INGEST-20261128-01",
    "readings": [
      {
        "meterId": "mtr_55410",
        "timestamp": "2026-11-28T00:00:00Z",
        "readingValue": 10250.75,
        "readingType": "CumulativeKwh",
        "timeBand": "Peak"
      }
    ]
  }
  ```
- **Response Details:**
  ```json
  {
    "acceptedCount": 1,
    "rolloversDetected": 0,
    "anomaliesFlagged": 0,
    "ingestedReadings": [
      { "readingId": "rdg_7712", "meterId": "mtr_55410", "calculatedDeltaKwh": 14.50 }
    ]
  }
  ```

---

## 4. Correct Reading
- **Route:** `POST /api/v1/energy_conversion/correct-reading`
- **Role:** `Operator`, `MeterAdmin`
- **Purpose:** Retroactively correct an erroneous reading with mandatory audit justification, triggering billing recalculation & adjustment line items.
- **Request Data Payload:**
  ```json
  {
    "readingId": "rdg_7712",
    "correctedReadingValue": 10245.50,
    "reasonCode": "METER_CALIBRATION_OFFSET",
    "auditReason": "Hardware technician verified 5.25 kWh offset during onsite visit"
  }
  ```
- **Response Details:**
  ```json
  {
    "correctionId": "corr_3301",
    "previousValue": 10250.75,
    "newValue": 10245.50,
    "adjustedDeltaKwh": -5.25,
    "affectedInvoiceId": "inv_202611_001",
    "adjustmentStatus": "CREDIT_NOTE_QUEUED"
  }
  ```

---

## 5. Create Tariff
- **Route:** `POST /api/v1/energy_conversion/create-tariff`
- **Role:** `BillingAdmin`
- **Purpose:** Define Time-Of-Use (TOU) rates, peak/off-peak schedules, and multi-tier consumption pricing slices.
- **Request Data Payload:**
  ```json
  {
    "tariffCode": "TOU_COMMERCIAL_2026",
    "name": "Commercial Time-Of-Use 2026",
    "currency": "EGP",
    "effectiveFrom": "2026-01-01T00:00:00Z",
    "effectiveTo": null,
    "timeBands": [
      { "bandName": "Peak", "startTime": "18:00:00", "endTime": "23:00:00", "ratePerKwh": 2.15 },
      { "bandName": "Shoulder", "startTime": "07:00:00", "endTime": "18:00:00", "ratePerKwh": 1.45 },
      { "bandName": "OffPeak", "startTime": "23:00:00", "endTime": "07:00:00", "ratePerKwh": 0.85 }
    ],
    "tiers": [
      { "tierNumber": 1, "maxKwh": 1000, "multiplier": 1.0 },
      { "tierNumber": 2, "maxKwh": null, "multiplier": 1.25 }
    ]
  }
  ```
- **Response Details:**
  ```json
  {
    "tariffId": "tar_comm_2026",
    "status": "Active",
    "createdDate": "2026-11-28T00:15:00Z"
  }
  ```

---

## 6. Simulate Tariff On Meter
- **Route:** `POST /api/v1/energy_conversion/simulate-tariff-on-meter`
- **Role:** `BillingAdmin`, `CustomerService`
- **Purpose:** Run hypothetical bill calculations on historical readings using a target tariff without creating real invoices.
- **Request Data Payload:**
  ```json
  {
    "meterId": "mtr_55410",
    "targetTariffId": "tar_comm_2026",
    "simulationPeriodStart": "2026-10-01T00:00:00Z",
    "simulationPeriodEnd": "2026-10-31T23:59:59Z"
  }
  ```
- **Response Details:**
  ```json
  {
    "currentTotalCost": 1850.50,
    "simulatedTotalCost": 1620.25,
    "costDifference": -230.25,
    "breakdownByTimeBand": {
      "Peak": { "kwh": 350.0, "cost": 752.50 },
      "Shoulder": { "kwh": 600.0, "cost": 870.00 },
      "OffPeak": { "kwh": 250.0, "cost": 212.50 }
    }
  }
  ```

---

## 7. Run Billing Job
- **Route:** `POST /api/v1/energy_conversion/run-billing-job`
- **Role:** `BillingSystem`, `BillingAdmin`
- **Purpose:** Idempotently generate periodic invoices for all active meters in an organization. Re-running the job does not generate duplicate bills.
- **Request Data Payload:**
  ```json
  {
    "billingPeriodStart": "2026-10-01T00:00:00Z",
    "billingPeriodEnd": "2026-10-31T23:59:59Z",
    "targetOrganizationId": "org_1",
    "dueDate": "2026-11-20T00:00:00Z"
  }
  ```
- **Response Details:**
  ```json
  {
    "jobExecutionId": "job_bill_202610_01",
    "status": "COMPLETED",
    "invoicesGenerated": 450,
    "invoicesSkippedAlreadyBilled": 50,
    "totalBilledAmount": 482930.50,
    "currency": "EGP"
  }
  ```

---

## 8. Import Bank Statement For Reconciliation
- **Route:** `POST /api/v1/energy_conversion/import-bank-statement-for-reconciliation`
- **Role:** `Finance`
- **Purpose:** Ingest bank transactions and auto-reconcile with open invoices.
- **Request Data Payload:**
  ```json
  {
    "statementReference": "BNK-STMT-202611-01",
    "bankName": "National Bank of Egypt",
    "transactions": [
      {
        "transactionReference": "TX-998812",
        "bookingDate": "2026-11-15T12:30:00Z",
        "amount": 1850.50,
        "narrative": "INV-202610-001 Cust 8821",
        "currency": "EGP"
      }
    ]
  }
  ```
- **Response Details:**
  ```json
  {
    "statementId": "stmt_7721",
    "totalTransactions": 1,
    "autoMatchedCount": 1,
    "unmatchedCount": 0
  }
  ```

---

## 9. Manual Reconciliation Match
- **Route:** `POST /api/v1/energy_conversion/manual-reconciliation-match`
- **Role:** `Finance`, `Operator`
- **Purpose:** Manually link an unmatched payment transaction to one or more invoices.
- **Request Data Payload:**
  ```json
  {
    "bankTransactionId": "tx_998812",
    "invoiceId": "inv_202610_001",
    "allocatedAmount": 1850.50,
    "notes": "Matched manually by phone confirmation with client"
  }
  ```
- **Response Details:**
  ```json
  {
    "reconciliationId": "rec_4412",
    "invoiceStatus": "PAID",
    "remainingUnallocatedAmount": 0.00
  }
  ```

---

## 10. Export Regulatory Report
- **Route:** `POST /api/v1/energy_conversion/export-regulatory-report`
- **Role:** `Regulatory`, `Admin`
- **Purpose:** Generate compliance & regulatory summary report (JSON/CSV) detailing aggregate energy distributed and peak load factors.
- **Request Data Payload:**
  ```json
  {
    "reportType": "NATIONAL_GRID_COMPLIANCE",
    "periodYear": 2026,
    "periodQuarter": 3,
    "format": "JSON"
  }
  ```
- **Response Details:**
  ```json
  {
    "reportId": "rep_reg_2026_q3",
    "totalMWhSupplied": 14250.75,
    "peakHourKwh": 8420.00,
    "anomalousMetersReported": 3,
    "downloadUrl": "/reports/rep_reg_2026_q3.json"
  }
  ```

---

## 11. Query Customer Consumption
- **Route:** `POST /api/v1/energy_conversion/query-customer-consumption`
- **Role:** `CustomerService`, `Customer`
- **Purpose:** Query aggregated consumption and cost analytics for a customer across meters.
- **Request Data Payload:**
  ```json
  {
    "customerId": "cust_8821",
    "fromDate": "2026-10-01T00:00:00Z",
    "toDate": "2026-10-31T23:59:59Z",
    "interval": "Daily"
  }
  ```
- **Response Details:**
  ```json
  {
    "customerId": "cust_8821",
    "totalKwh": 1200.00,
    "totalCost": 1850.50,
    "intervals": [
      { "date": "2026-10-01", "kwh": 38.7, "peakKwh": 12.0, "offPeakKwh": 26.7 }
    ]
  }
  ```

---

## 12. Deactivate Meter
- **Route:** `POST /api/v1/energy_conversion/deactivate-meter`
- **Role:** `MeterAdmin`, `FieldOperator`
- **Purpose:** Decommission a meter, preventing future readings and billing jobs.
- **Request Data Payload:**
  ```json
  {
    "meterId": "mtr_55410",
    "deactivationReason": "REPLACED_WITH_SMART_IOT_METER",
    "finalReading": 10550.00
  }
  ```
- **Response Details:**
  ```json
  {
    "meterId": "mtr_55410",
    "status": "Deactivated",
    "finalReadingId": "rdg_8899",
    "deactivatedAt": "2026-11-28T00:15:00Z"
  }
  ```

---

## 13. Generate Settlement Summary
- **Route:** `POST /api/v1/energy_conversion/generate-settlement-summary`
- **Role:** `SettlementAdmin`, `Finance`
- **Purpose:** Produce financial settlement breakdown across grid participants, grid feed-ins, and retail billing.
- **Request Data Payload:**
  ```json
  {
    "settlementCycle": "2026-M10",
    "organizationId": "org_1"
  }
  ```
- **Response Details:**
  ```json
  {
    "settlementId": "set_202610_01",
    "totalRetailRevenue": 482930.50,
    "gridTransmissionCosts": 120000.00,
    "netSettlementAmount": 362930.50
  }
  ```

---

## 14. Detect Negative Consumption
- **Route:** `POST /api/v1/energy_conversion/detect-negative-consumption`
- **Role:** `Ops`, `Support`
- **Purpose:** Scan readings for anomalies where consumption is negative without solar reverse-metering flags.
- **Request Data Payload:**
  ```json
  {
    "scanPeriodStart": "2026-11-01T00:00:00Z",
    "scanPeriodEnd": "2026-11-28T00:00:00Z",
    "thresholdKwh": -0.01
  }
  ```
- **Response Details:**
  ```json
  {
    "anomaliesDetected": 2,
    "records": [
      {
        "meterId": "mtr_771",
        "readingId": "rdg_1201",
        "dropKwh": -120.5,
        "isRolloverChecked": true,
        "flaggedAsTamperingRisk": true
      }
    ]
  }
  ```

---

## 15. Subscribe Webhooks For Invoices
- **Route:** `POST /api/v1/energy_conversion/subscribe-webhooks-for-invoices`
- **Role:** `Integration`, `BillingAdmin`
- **Purpose:** Register webhook callbacks for events like `invoice.created`, `invoice.paid`, `meter.anomaly_detected`.
- **Request Data Payload:**
  ```json
  {
    "targetUrl": "https://erp.clientenergy.com/webhooks/billing",
    "events": ["invoice.created", "invoice.paid"],
    "secretKey": "whsec_verySecureSecret123"
  }
  ```
- **Response Details:**
  ```json
  {
    "subscriptionId": "sub_wh_551",
    "status": "Active",
    "createdAt": "2026-11-28T00:15:00Z"
  }
  ```

---

## 16. Get Reading Telemetry
- **Route:** `POST /api/v1/energy_conversion/get-reading-telemetry`
- **Role:** `Support`, `Engineer`
- **Purpose:** Diagnostic retrieval of instantaneous voltage, frequency, power factor, and raw register dumps.
- **Request Data Payload:**
  ```json
  {
    "meterId": "mtr_55410",
    "timeWindowMinutes": 60
  }
  ```
- **Response Details:**
  ```json
  {
    "meterId": "mtr_55410",
    "voltageL1": 220.4,
    "frequencyHz": 50.01,
    "powerFactor": 0.96,
    "lastSignalStrengthDbm": -68
  }
  ```

---

## 17. Upload Calibration Data
- **Route:** `POST /api/v1/energy_conversion/upload-calibration-data`
- **Role:** `Engineer`
- **Purpose:** Record laboratory or field calibration multiplier and offset constants for precision metering.
- **Request Data Payload:**
  ```json
  {
    "meterId": "mtr_55410",
    "calibrationCertificateNumber": "CAL-CERT-9981",
    "multiplierFactor": 1.0004,
    "offsetKwh": -0.02,
    "certifiedBy": "National Metrology Authority"
  }
  ```
- **Response Details:**
  ```json
  {
    "calibrationId": "cal_1109",
    "appliedFrom": "2026-11-28T00:15:00Z",
    "status": "Active"
  }
  ```

---

## 18. Get Audit Trail For Meter
- **Route:** `POST /api/v1/energy_conversion/get-audit-trail-for-meter`
- **Role:** `Auditor`, `Admin`
- **Purpose:** Query immutable audit logs for any lifecycle changes, corrections, or deactivations on a meter.
- **Request Data Payload:**
  ```json
  {
    "meterId": "mtr_55410",
    "limit": 20
  }
  ```
- **Response Details:**
  ```json
  {
    "meterId": "mtr_55410",
    "auditTrail": [
      {
        "action": "CORRECT_READING",
        "actor": "user_123",
        "timestamp": "2026-11-28T00:15:00Z",
        "summary": "Adjusted reading rdg_7712 by -5.25 kWh"
      }
    ]
  }
  ```

---

## 19. Manage Tariff Simulations
- **Route:** `POST /api/v1/energy_conversion/manage-tariff-simulations`
- **Role:** `Admin`, `BillingAdmin`
- **Purpose:** Batch-run simulations across customer cohorts to test rate-structure impact before public release.
- **Request Data Payload:**
  ```json
  {
    "proposedTariffId": "tar_comm_2026",
    "customerSegment": "Commercial",
    "sampleMeterIds": ["mtr_55410", "mtr_55411"],
    "analysisWindowMonths": 3
  }
  ```
- **Response Details:**
  ```json
  {
    "batchSimulationId": "sim_batch_990",
    "metersAnalyzed": 2,
    "aggregateProjectedRevenueChangePercent": -4.2,
    "summaryUrl": "/simulations/sim_batch_990.json"
  }
  ```

---

## 20. Export Billing CSV
- **Route:** `POST /api/v1/energy_conversion/export-billing-CSV`
- **Role:** `Operator`, `Finance`
- **Purpose:** Export full billing cycle line items to CSV for ERP integration or regulatory archiving.
- **Request Data Payload:**
  ```json
  {
    "billingPeriod": "2026-10",
    "includeLineItems": true
  }
  ```
- **Response Details:**
  ```json
  {
    "fileId": "export_billing_202610.csv",
    "totalRows": 1420,
    "fileSizeBytes": 154200,
    "downloadUrl": "/exports/export_billing_202610.csv"
  }
  ```
