# 02 — Data Model

Status markers: **Current** = exists in code today · **Planned** = target per PRD · **Open issue** = known bug/risk · **Resolved** = fixed 2026-11-19.

> Update 2026-11-19: the data model was refactored (1:N payment, 1:N participant↔registration,
> `TransportSection` added, dead columns removed, migrations reset to a single clean
> `InitialCreate`). This file now reflects the fixed model.

## 1. Current entities (verified in `CampingRohani/Model/`)

### Camp (`Model/Camp.cs`) — table `Camps`

| Field | Type | Notes |
|---|---|---|
| `CampId` | int, PK | |
| `CampName` | string | e.g., "CAMPING ROHANI SD 2026", "…SMP-SMA 2026", "…MAHASISWA 2026" |
| `CampCode` | string, unique index | prefix for registration codes, e.g. `TGMH27` (see §6). Required: registration fails while it is blank |
| `Price` | decimal | base price (HPP). PRD BR-01: SD 350.000, SMP 250.000, Mahasiswa 350.000 |
| `CampLocation`, `CampTheme` | string | |
| `ParticipantCategory` | string | e.g., SD / SMP / Mahasiswa |
| `IsRegistrationOpen` | bool | manual open/close; PRD FR-06 adds automatic closure. Code checks `Camp.AcceptsRegistration` (open **and** not started yet), not this flag alone |
| `StartDate`, `EndDate` | DateTime | D-day = `StartDate` for refund rules (BR-06) |
| `CreatedTime`, `UpdatedTime` | DateTime | |
| Nav | | `Registrations`, `Regions`, `TransportSections` |

> **Resolved:** `Camp.ContactPersons` (and its shadow FK `ContactPerson.CampId`) removed.
> Contact persons are reachable via `Region → ContactPersons`.

### Region (`Model/Region.cs`) — table `Regions`

| Field | Type | Notes |
|---|---|---|
| `RegionId` | int, PK, `ValueGeneratedNever` | seeder uses explicit ids 0..9 |
| `RegionName` | string | e.g., Jakarta, Malang |
| `CampId` | int FK → Camp | |
| Nav | | `Camp`, `ContactPersons` |

### ContactPerson (`Model/ContactPerson.cs`) — table `ContactPersons`

| Field | Type | Notes |
|---|---|---|
| `ContactPersonId` | int, PK | |
| `RegionId` | int FK → Region | |
| `Name`, `Phone` | string | |
| `AccountNumber`, `AccountName`, `BankName` | string | bank account the participant transfers to |
| Nav | | `Region`, `AssignedRegistrations` (junction), `Payments` |

### Participant (`Model/Participant.cs`) — table `Participants`

| Field | Type | Notes |
|---|---|---|
| `ParticipantId` | string, PK | generated: `P` + year + 4-digit running (e.g. `P20260001`) |
| `IdNum` | int | running number (race condition — see §4) |
| `RegionId` | int FK → Region | |
| `TransportSectionId` | int? FK → TransportSection | optional transport seat (FR-12) |
| `Name` | string (200) | |
| `Age` | int | |
| `Phone`, `Email`, `Parish` | string | |
| `AdditionalDescription` | string (2000) | |
| `RegistrationTime`, `CreatedTime`, `UpdatedTime` | DateTime | |
| Nav | | `Region`, `TransportSection`, `Registrations` (1:N) |

> **Resolved:** `Participant.Registration` (1:1) → `Registrations` (1:N). A participant can now
> register for multiple camps (one per camp, enforced by a unique index on Registration).

### Registration (`Model/Registration.cs`) — table `Registrations`

| Field | Type | Notes |
|---|---|---|
| `RegistrationId` | string, PK | generated: `CampCode` + `-` + 4-digit running (e.g. `TGMH27-0001`) |
| `ParticipantId` | string FK → Participant (required) | 1:N with participant |
| `CampId` | int FK → Camp (required) | |
| `ContactPersonAssignments` | nav | junction `RegistrationContactPersons` |
| `Payments` | nav (1:N) | one registration → many payments (DP, Full, Transport, …) |
| `RegistrationTime`, `CreatedTime`, `UpdatedTime` | DateTime | |

> **Resolved:** removed `PaymentId` + `Payment` (singular). Payment is now a 1:N collection with
> the FK on `Payment.RegistrationId`. Unique index `(ParticipantId, CampId)`
> supports BR-11. Each web registration creates a new participant, so the actual duplicate check is
> same name + phone per camp in `RegistrationPage` (ignores case, extra spaces and phone format).

### RegistrationContactPerson (`Model/RegistrationContactPerson.cs`) — junction

| Field | Type | Notes |
|---|---|---|
| `RegistrationContactPersonId` | int, PK | |
| `RegistrationId` | string FK → Registration | Cascade delete |
| `ContactPersonId` | int FK → ContactPerson | Restrict delete |
| `AssignedDate` | DateTime | |
| `IsPrimary` | bool | "one primary per registration" enforced in code (see §4) |
| `Notes` | string? | |

### Payment (`Model/Payment.cs`) — table `Payments`

| Field | Type | Notes |
|---|---|---|
| `PaymentId` | string, PK | generated: 2-digit camp id + `ddMMyyyy` + 4-digit running |
| `IdNum` | int | running number (race condition) |
| `RegistrationId` | string FK → Registration (required) | 1:N with registration |
| `ContactPersonId` | int? FK → ContactPerson | nullable until a real payment is submitted |
| `Amount` | decimal (18,2) | |
| `PaymentType` | enum | see §2 |
| `Status` | enum, default `Pending` | see §2 |
| `DirectoryProofImage` | string? | proof image path (stored outside `wwwroot` under `App_Data/Proofs`) |
| `Notes` | string? | user's note on the transfer |
| `RejectionReason` | string? | admin reason when a proof is rejected (UC-05) |
| `PaymentTime`, `CreatedTime`, `UpdatedTime` | DateTime | |

> **Resolved:** removed `CampId`/`Camp` (redundant — derivable via Registration). `RegistrationId`
> is now required (non-null) and no longer unique (a registration has many payments).

### TransportSection (`Model/TransportSection.cs`) — table `TransportSections` *(new)*

| Field | Type | Notes |
|---|---|---|
| `TransportSectionId` | int, PK | |
| `CampId` | int FK → Camp (required) | |
| `Name`, `Route`, `DeparturePoint` | string | |
| `DepartureTime` | DateTime | |
| `Capacity` | int | FR-12 |
| `Cost` | decimal (18,2) | |
| `MarkupPercent` | decimal (18,2) | PRD BR-02 / OQ-3 |
| `Price` | decimal (18,2) | = `Cost * (1 + MarkupPercent/100)` |
| `PicName`, `PicPhone` | string | **temporary plain-text PIC** until a Users table exists |
| Nav | | `Camp`, `Participants` |

### Counters (atomic ID generation — added 2026-11-20)

| Entity | Table | Key / scope | Notes |
|---|---|---|---|
| `RegistrationCounter` | `RegistrationCounters` | `CampId` | per-camp sequence → `{CampCode}-{running:D4}` |
| `PaymentCounter` | `PaymentCounters` | `(CampId, CounterDate)` | per-camp-per-day → `{CampId:D2}{ddMMyyyy}{running:D4}` |
| `ParticipantCounter` | `ParticipantCounters` | `Year` | per-year → `P{year}{running:D4}` |

Incremented by `Services/CounterService` using a transaction + `SELECT … FOR UPDATE`
(pessimistic row lock) — the database serializes concurrent requests. The registration flow
wraps the counter increments **and** the entity inserts in a single transaction.

## 2. Enums

`PaymentType` (current): `DP, Full, Transportation, CancelFull, CancelDP, CancelTransportation, NotPaid`
— **Planned:** add `EarlyBird` (PRD BR-03/BR-05) and refund variants.

`PaymentStatus` (current): `Pending, Verified, Success, Rejected`.

## 3. Relationships (current, after refactor)

```mermaid
erDiagram
    CAMP ||--o{ REGION : "Region.CampId"
    CAMP ||--o{ REGISTRATION : "Registration.CampId"
    CAMP ||--o{ TRANSPORT_SECTION : "TransportSection.CampId"
    REGION ||--o{ CONTACT_PERSON : "ContactPerson.RegionId"
    REGION ||--o{ PARTICIPANT : "Participant.RegionId"
    TRANSPORT_SECTION ||--o{ PARTICIPANT : "Participant.TransportSectionId"
    CONTACT_PERSON ||--o{ REGISTRATION_CONTACT_PERSON : "junction"
    CONTACT_PERSON ||--o{ PAYMENT : "Payment.ContactPersonId"
    PARTICIPANT ||--o{ REGISTRATION : "Registration.ParticipantId (unique with CampId)"
    REGISTRATION ||--o{ REGISTRATION_CONTACT_PERSON : "junction"
    REGISTRATION ||--o{ PAYMENT : "Payment.RegistrationId"
```

## 4. Known data-model issues (status)

| # | Issue | Status |
|---|---|---|
| 1 | Double-sided 1:1 `Registration↔Payment` (two FK columns, EF split) | ✅ **Resolved** — single 1:N FK on `Payment.RegistrationId` |
| 2 | `Payment.CampId` redundant (derivable via Registration) | ✅ **Resolved** — removed |
| 3 | `Camp.ContactPersons` → shadow `ContactPerson.CampId` (orphan path) | ✅ **Resolved** — removed |
| 4 | `Participant → Region` Cascade delete (region delete would wipe participants) | ✅ **Resolved** — now `NoAction` |
| 5 | Filtered index `HasFilter("[IsPrimary] = 1")` (SQL Server syntax, invalid on MySQL) | ✅ **Resolved** — removed; "one primary CP per registration" to be enforced in the service layer |
| 6 | `Participant ↔ Registration` was 1:1 (couldn't register for multiple camps) | ✅ **Resolved** — 1:N + unique `(ParticipantId, CampId)` |
| 7 | Model / migrations / live DB drift (stale `camps.RegionId`, snapshot `ContactPerson.CampId`) | ✅ **Resolved** — migrations reset to a single clean `InitialCreate`; dev DB must be drop/recreated |
| 8 | `CampCounter` triple-`DbSet` (three counters share one table) | ✅ **Resolved** — three purpose-built counter tables (`RegistrationCounters`, `PaymentCounters`, `ParticipantCounters`) |
| 9 | Non-atomic running numbers — `max(IdNum)+1` and `CampCounter` read+increment without transaction/unique index → duplicate IDs under concurrency | ✅ **Resolved** — `CounterService` does row-locked (`FOR UPDATE`) increments inside a transaction; the registration flow commits counters + inserts atomically |
| 10 | Enums stored as raw `int` | ⚠️ **Open** — store as string, or accept with an explicit mapping |

## 5. Planned schema changes (remaining, per PRD)

| Change | Purpose | PRD ref |
|---|---|---|
| `Users` table (or ASP.NET Identity tables) | Master/Admin/Suster/Transport PIC accounts (then replace `TransportSection.PicName/PicPhone` with a `PicUserId` FK) | FR-17 |
| `Camp.RegistrationDeadline`, `Camp.WaGroupLink` | auto-close + WA group link | FR-06, FR-16, BR-13 |
| `Registration.RegistrarType` / `RegistrarId` | who created it: Self / Suster / Admin / GForm | FR-03, FR-05, BR-12 |
| `Registration.IsCancelled`, `CancellationTime`, `CancellationReason` | cancellation state | FR-11 |
| `PaymentType.EarlyBird` (+ discount fields) | early-bird pricing | BR-05, OQ-2 |
| `Participant.ParticipantRole` (Participant / Chaperone) + chaperone link | chaperone support | FR-04, BR-09 |
| `Refund` table | refund records & audit | FR-11, FR-18 |
| `ImportLog` / `GformRowId` on Registration | idempotent GForm import | FR-05, BR-11 |
| `AuditLog` table | sensitive-action audit | FR-18 |

## 6. ID generation rules (current)

| ID | Format | Scope | Generator |
|---|---|---|---|
| Registration | `{CampCode}-{running:D4}` e.g. `TGMH27-0001` | per camp | `ICounterService.NextRegistrationAsync` |
| Participant | `P{year}{running:D4}` e.g. `P20260001` | per year | `ICounterService.NextParticipantAsync` |
| Payment | `{CampId:D2}{ddMMyyyy}{running:D4}` | per camp per day | `ICounterService.NextPaymentAsync` |

### Registration code (decided 2026-12-31)

`CampCode` = site + category + 2-digit camp year. Each camp counts from `0001`.

| Camp | `CampCode` | First code |
|---|---|---|
| Tumpang Mahasiswa 2027 | `TGMH27` | `TGMH27-0001` |
| Tumpang SD 2027 | `TGSD27` | `TGSD27-0001` |
| Tumpang Siswa 2027 | `TGSW27` | `TGSW27-0001` |
| Cikanyere Siswa (future site) | `CESW27` | `CESW27-0001` |

- **Year, not full date:** camp dates can move after codes are sent out; the year rarely does.
- **New year or site:** add a camp with its own `CampCode` (`TGMH28`, `CESW27`). No code change needed.
- **Two batches in one year:** add a letter, e.g. `TGMH27B`.
- **Never change `CampCode` once registration opens.** Issued codes are primary keys and are not rewritten.
- Cek Pendaftaran ignores case, spaces and dashes (`tgmh27 0001` works). Logic: `Helper/RegistrationCode.cs`.

All increments are atomic (transaction + `FOR UPDATE` row lock); the registration flow commits
counters and inserts in one transaction. `Participant.IdNum` / `Payment.IdNum` still store the
running number for compatibility.

⚠ IDs are sequential/predictable — acceptable for internal use but never a security boundary.
The payment page therefore needs code + phone, not the code alone
(see [Security Hardening §2.7](07-Security-Hardening.md)).
