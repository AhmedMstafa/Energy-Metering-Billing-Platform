# Energy Metering & Billing Platform — Database Schema Specification

This document defines the complete relational schema for PostgreSQL / SQL Server.
All financial amounts and energy quantities (kWh) use `decimal(18,4)`.

---

## 1. Table Definitions

### 1.1 `Organizations`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Organization / Tenant identifier (e.g. `org_1`) |
| `Name` | `VARCHAR(200)` | NOT NULL | Utility provider or company name |
| `Currency` | `VARCHAR(10)` | NOT NULL, DEFAULT 'EGP' | Default billing currency |
| `CreatedAt` | `TIMESTAMPTZ` | NOT NULL | Creation timestamp |
| `IsActive` | `BOOLEAN` | NOT NULL, DEFAULT TRUE | Status flag |

---

### 1.2 `Meters`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Meter unique ID (e.g. `mtr_55410`) |
| `OrganizationId` | `VARCHAR(50)` | FK -> Organizations(Id) | Tenant owner |
| `SerialNumber` | `VARCHAR(100)` | NOT NULL, UNIQUE | Meter hardware serial number |
| `MeterType` | `VARCHAR(50)` | NOT NULL | `SmartSinglePhase`, `SmartThreePhase`, `Analog` |
| `DialDigits` | `INT` | NOT NULL, DEFAULT 6 | Max digits on dial register (e.g. 5 or 6) |
| `MaxMeterValue` | `DECIMAL(18,4)`| NOT NULL | Rollover ceiling (e.g. 999999.0000) |
| `Status` | `VARCHAR(30)` | NOT NULL | `Active`, `Suspended`, `Deactivated` |
| `CustomerId` | `VARCHAR(50)` | NOT NULL | Associated consumer identifier |
| `TariffId` | `VARCHAR(50)` | FK -> Tariffs(Id) | Current assigned tariff |
| `InstallationDate`| `TIMESTAMPTZ` | NOT NULL | Commissioning date |
| `DeactivatedAt` | `TIMESTAMPTZ` | NULL | Decommission date |
| `CreatedAt` | `TIMESTAMPTZ` | NOT NULL | Audit timestamp |

---

### 1.3 `MeterReadings`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Reading identifier (e.g. `rdg_7712`) |
| `MeterId` | `VARCHAR(50)` | FK -> Meters(Id) | Meter reference |
| `ReadingTimestamp`| `TIMESTAMPTZ` | NOT NULL | Exact time reading was recorded |
| `RawValue` | `DECIMAL(18,4)`| NOT NULL | Cumulative register reading from device |
| `CalculatedDeltaKwh`| `DECIMAL(18,4)`| NOT NULL | Delta consumption since previous reading |
| `IsRollover` | `BOOLEAN` | NOT NULL, DEFAULT FALSE| True if calculated across rollover threshold |
| `TimeBand` | `VARCHAR(30)` | NOT NULL | `Peak`, `Shoulder`, `OffPeak` |
| `BatchId` | `VARCHAR(50)` | NULL | Ingestion batch reference |
| `IsCorrected` | `BOOLEAN` | NOT NULL, DEFAULT FALSE| True if superseded by correction |
| `CreatedAt` | `TIMESTAMPTZ` | NOT NULL | Ingestion timestamp |

---

### 1.4 `ReadingCorrections`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Correction ID |
| `ReadingId` | `VARCHAR(50)` | FK -> MeterReadings(Id)| Original reading |
| `PreviousRawValue` | `DECIMAL(18,4)`| NOT NULL | Original erroneous value |
| `CorrectedRawValue`| `DECIMAL(18,4)`| NOT NULL | New verified value |
| `DeltaDifferenceKwh`| `DECIMAL(18,4)`| NOT NULL | Net adjustment (e.g. -5.25 kWh) |
| `ReasonCode` | `VARCHAR(50)` | NOT NULL | e.g. `METER_CALIBRATION_OFFSET` |
| `AuditReason` | `TEXT` | NOT NULL | Detailed justification narrative |
| `CorrectedBy` | `VARCHAR(50)` | NOT NULL | Operator user ID |
| `CreatedAt` | `TIMESTAMPTZ` | NOT NULL | Timestamp of correction |

---

### 1.5 `NegativeConsumptionAnomalies`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Anomaly ID |
| `MeterId` | `VARCHAR(50)` | FK -> Meters(Id) | Flagged meter |
| `ReadingId` | `VARCHAR(50)` | FK -> MeterReadings(Id)| Flagged reading |
| `PreviousReadingValue`| `DECIMAL(18,4)`| NOT NULL | Prior cumulative value |
| `CurrentReadingValue` | `DECIMAL(18,4)`| NOT NULL | Negative drop reading value |
| `DropDifferenceKwh` | `DECIMAL(18,4)`| NOT NULL | Negative quantity (e.g. -120.5 kWh) |
| `InvestigationStatus`| `VARCHAR(30)` | NOT NULL | `Pending`, `Investigating`, `Dismissed`, `ConfirmedTampering` |
| `FlaggedAt` | `TIMESTAMPTZ` | NOT NULL | Detection timestamp |

---

### 1.6 `Tariffs`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Tariff ID (e.g. `tar_comm_2026`) |
| `OrganizationId` | `VARCHAR(50)` | FK -> Organizations(Id)| Tenant context |
| `TariffCode` | `VARCHAR(50)` | NOT NULL, UNIQUE | Human code (e.g. `TOU_COMMERCIAL_2026`) |
| `Name` | `VARCHAR(200)` | NOT NULL | Display name |
| `Currency` | `VARCHAR(10)` | NOT NULL | Currency code (e.g. `EGP`) |
| `EffectiveFrom` | `TIMESTAMPTZ` | NOT NULL | Active start date |
| `EffectiveTo` | `TIMESTAMPTZ` | NULL | Expiration date |
| `IsActive` | `BOOLEAN` | NOT NULL, DEFAULT TRUE | Status flag |

---

### 1.7 `TariffTimeBands`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Time band ID |
| `TariffId` | `VARCHAR(50)` | FK -> Tariffs(Id) | Parent tariff |
| `BandType` | `VARCHAR(30)` | NOT NULL | `Peak`, `Shoulder`, `OffPeak` |
| `StartTime` | `TIME` | NOT NULL | Daily start time (e.g. `18:00:00`) |
| `EndTime` | `TIME` | NOT NULL | Daily end time (e.g. `23:00:00`) |
| `RatePerKwh` | `DECIMAL(18,4)`| NOT NULL | Base cost per kWh |

---

### 1.8 `TariffTiers`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Tier ID |
| `TariffId` | `VARCHAR(50)` | FK -> Tariffs(Id) | Parent tariff |
| `TierNumber` | `INT` | NOT NULL | 1, 2, 3... |
| `MaxKwh` | `DECIMAL(18,4)`| NULL | Upper bound threshold (NULL for highest tier) |
| `RateMultiplier` | `DECIMAL(18,4)`| NOT NULL, DEFAULT 1.0000 | Multiplier over base band rate |

---

### 1.9 `BillingJobExecutions` (Idempotency Enforcer)
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Execution ID (e.g. `job_bill_202610_01`) |
| `OrganizationId` | `VARCHAR(50)` | FK -> Organizations(Id)| Tenant |
| `BillingPeriodStart`| `TIMESTAMPTZ` | NOT NULL | Cycle start |
| `BillingPeriodEnd` | `TIMESTAMPTZ` | NOT NULL | Cycle end |
| `IdempotencyHash` | `VARCHAR(128)`| NOT NULL, UNIQUE | SHA-256 of `(OrgId, Start, End)` |
| `Status` | `VARCHAR(30)` | NOT NULL | `Running`, `Completed`, `Failed` |
| `InvoicesGenerated`| `INT` | NOT NULL, DEFAULT 0 | Count of created invoices |
| `TotalBilledAmount`| `DECIMAL(18,4)`| NOT NULL, DEFAULT 0.0000| Sum of generated invoices |
| `StartedAt` | `TIMESTAMPTZ` | NOT NULL | Execution start time |
| `CompletedAt` | `TIMESTAMPTZ` | NULL | Finish timestamp |

---

### 1.10 `Invoices`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Invoice ID (e.g. `inv_202610_001`) |
| `MeterId` | `VARCHAR(50)` | FK -> Meters(Id) | Meter billed |
| `CustomerId` | `VARCHAR(50)` | NOT NULL | Customer identifier |
| `BillingJobId` | `VARCHAR(50)` | FK -> BillingJobExecutions(Id)| Batch origin |
| `PeriodStart` | `TIMESTAMPTZ` | NOT NULL | Period from |
| `PeriodEnd` | `TIMESTAMPTZ` | NOT NULL | Period to |
| `TotalKwh` | `DECIMAL(18,4)`| NOT NULL | Total consumption consumed |
| `SubTotalAmount` | `DECIMAL(18,4)`| NOT NULL | Pre-tax charges |
| `TaxAmount` | `DECIMAL(18,4)`| NOT NULL, DEFAULT 0.0000| Value-added tax |
| `TotalAmount` | `DECIMAL(18,4)`| NOT NULL | Grand total payable |
| `PaidAmount` | `DECIMAL(18,4)`| NOT NULL, DEFAULT 0.0000| Total matched payments |
| `Status` | `VARCHAR(30)` | NOT NULL | `Issued`, `PartiallyPaid`, `Paid`, `Cancelled` |
| `DueDate` | `TIMESTAMPTZ` | NOT NULL | Payment deadline |
| `CreatedAt` | `TIMESTAMPTZ` | NOT NULL | Issue timestamp |

---

### 1.11 `InvoiceLineItems`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Line item ID |
| `InvoiceId` | `VARCHAR(50)` | FK -> Invoices(Id) | Parent invoice |
| `LineType` | `VARCHAR(30)` | NOT NULL | `EnergyCharge`, `FixedCustomerFee`, `AdjustmentCorrection` |
| `TimeBand` | `VARCHAR(30)` | NULL | Peak, Shoulder, OffPeak |
| `Kwh` | `DECIMAL(18,4)`| NOT NULL, DEFAULT 0.0000| Quantity billed |
| `RatePerKwh` | `DECIMAL(18,4)`| NOT NULL, DEFAULT 0.0000| Rate applied |
| `LineTotal` | `DECIMAL(18,4)`| NOT NULL | Total for line |

---

### 1.12 `BankStatements` & `BankTransactions`
| Table | Column | Type | Description |
|---|---|---|---|
| `BankStatements` | `Id` | `VARCHAR(50)` PK | Statement import ID |
| `BankStatements` | `StatementReference`| `VARCHAR(100)` NOT NULL | Bank file reference code |
| `BankStatements` | `BankName` | `VARCHAR(150)` NOT NULL | e.g. National Bank of Egypt |
| `BankTransactions`| `Id` | `VARCHAR(50)` PK | Transaction record ID |
| `BankTransactions`| `StatementId` | `VARCHAR(50)` FK | Parent statement |
| `BankTransactions`| `BookingDate` | `TIMESTAMPTZ` NOT NULL | Bank value date |
| `BankTransactions`| `Amount` | `DECIMAL(18,4)` NOT NULL| Payment deposit amount |
| `BankTransactions`| `Narrative` | `TEXT` NOT NULL | Memo / description |
| `BankTransactions`| `AllocatedAmount`| `DECIMAL(18,4)` DEFAULT 0| Matched sum |
| `BankTransactions`| `Status` | `VARCHAR(30)` NOT NULL | `Unmatched`, `AutoMatched`, `ManualMatched` |

---

### 1.13 `PaymentReconciliations`
| Column | Type | Constraints | Description |
|---|---|---|---|
| `Id` | `VARCHAR(50)` | PK | Match record ID |
| `BankTransactionId` | `VARCHAR(50)` | FK -> BankTransactions(Id)| Bank payment |
| `InvoiceId` | `VARCHAR(50)` | FK -> Invoices(Id) | Settled invoice |
| `MatchedAmount` | `DECIMAL(18,4)`| NOT NULL | Amount settled |
| `MatchType` | `VARCHAR(30)` | NOT NULL | `Automatic`, `Manual` |
| `MatchedBy` | `VARCHAR(50)` | NOT NULL | `System` or User ID |
| `MatchedAt` | `TIMESTAMPTZ` | NOT NULL | Reconciled timestamp |

---

### 1.14 `AuditLogs` & `IdempotencyKeys`
- `AuditLogs`: `(Id, OrganizationId, EntityName, EntityId, Action, ActorId, Timestamp, ChangesJson)`
- `IdempotencyKeys`: `(Key VARCHAR(128) PK, RequestPath, RequestHash, ResponseJson, StatusCode, CreatedAt, ExpiresAt)`
