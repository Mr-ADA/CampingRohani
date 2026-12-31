# Product Requirements Document
# Camping Rohani — Registration, Payment & Transportation System

| | |
|---|---|
| **Product** | Camping Rohani — Registration, Payment & Transportation Web Application |
| **Version** | 0.1 (Draft for approval) |
| **Date** | 2026-11-15 |
| **Status** | Draft — pending stakeholder approval |
| **Audience** | Committee (Master/Admin), Suster, developers |
| **Related docs** | [Flowcharts](../Flowcharts/README.md) · [Documentation](../Documentations/00-README.md) |

---

## 1. Executive Summary

Camping Rohani is a nationwide community event with three participant categories —
elementary students (*Siswa SD*), junior-high students (*SMP*), and university students
(*Mahasiswa*). Today, registration runs through a Google Form and payments are collected by
contact persons (CP), which produces the problems recorded in the meeting minutes: fund data
is not recorded completely, payment proofs are hard to review, the Google Form cannot close
automatically, cancellations near D-day are not controlled by rules, and transportation is not
separated per section.

This PRD defines the requirements to evolve the existing **CampingRohani web application**
(ASP.NET Core 8, Razor Pages, EF Core, MySQL) into the central administration system covering:

1. **Registration** — self-service, via Suster (proxy), chaperones (*pendamping*) for SD camp,
   and import of the existing Google Form data (hybrid approach agreed in the meeting).
2. **Payment** — DP, early-bird, full payment, and transportation fee, each with an uploaded
   proof of transfer and a verification workflow, so **all funds are recorded**.
3. **Rules** — automatic registration closure at the deadline and cancellation/refund rules
   (transport refundable until H-14, not refundable from H-7).
4. **Transportation** — separated per section, each with its own PIC ("orang transport"),
   capacity, price (cost + markup), and passenger list.
5. **Dashboards & recaps** — separate UIs for **Master**, **Admin**, **Suster**, and **User**,
   with automatic recaps of master data, Suster registrations, transport, and funds.

---

## 2. Background & Problem Statement

The table below maps every point of the meeting minutes to a problem/decision and to the
requirement that addresses it. Requirement IDs refer to [§7](#7-functional-requirements).

| # | Meeting point (minutes) | Problem / decision | Addressed by |
|---|---|---|---|
| 1 | CP ineffective for administration & fund recording → fund data not significant / not fully recorded | Payments are not recorded completely; no reliable fund ledger | FR-10, FR-14, FR-18 |
| 2 | Base price (HPP): Siswa 350, SMP 250, Mahasiswa 350; transport is marked up | Standard pricing required per category; transport price = cost + markup | FR-07, BR-01, BR-02 |
| 3 | All data collection uses the existing GForm; GForm data is sufficient | Keep GForm as a registration channel; its data must flow into the system | FR-05 |
| 4.1 | Concern: DP payment | DP must be supported and tracked | FR-08, BR-03 |
| 4.2 | Concern: early-bird payment | Early-bird payment/discount must be supported | FR-08, BR-05 |
| 4.3 | Concern: ineffective to open/view payment proofs | Proof viewer with zoom for admins; easy upload for users | FR-09, FR-10 |
| 5 | GForm cannot close automatically | Registration deadline must be enforced automatically | FR-06, FR-20 |
| 6 | Many cancellations near D-day; transport refundable until H-14, not refundable from H-7 | Refund rules engine with date-based decisions | FR-11, BR-06 |
| 7 | Parents forget to join the WA group | Show WA group link prominently + reminder | FR-16, BR-13 |
| 8 | Difficulty uploading payment proof | Simple, mobile-friendly upload flow | FR-09 |
| 9 | UI must differ for Master, Admin, and User | Role-based dashboards and permissions | FR-15, FR-17 |
| 10 | Keep using the registration GForm | GForm remains an intake channel (hybrid) | FR-05 |
| 11 | There is a chaperone (*pendamping*) for the SD camp | Chaperone as a participant type with fee and transport | FR-04, BR-09 |
| 12 | Automatic view of master data, suster, and transport recaps; transport data should be split per transport; transport PICs | Automatic recaps; per-transport separation; transport PIC role | FR-12, FR-14 |
| 13 | Some people register through a Suster | Proxy registration by Suster, tagged as registrar | FR-03, BR-12 |
| 14 | Transport separated per section | Transport section entity with own price and list | FR-12, BR-02 |
| 15 | Participant list | Filterable, exportable participant lists | FR-13 |
| 16 | Hybrid suggestion: custom website for registration + Google Apps Script for transport payment | Hybrid architecture: web app as source of truth, GForm/Sheets/Apps Script as helpers | FR-05, FR-20, §9 |

**Current state of the codebase** (verified 2026-11-15): the web app already has a partial
registration flow (camp → region → participant → placeholder payment) and a payment page whose
form submission is **not implemented**, no authentication, and an unprotected admin log page.
Full findings are in [Documentations/07-Security-Hardening.md](../Documentations/07-Security-Hardening.md)
and [notes-me.md](../notes-me.md). This PRD supersedes those unfinished parts.

---

## 3. Goals & Success Criteria

| ID | Goal | Measurable success criterion |
|---|---|---|
| G-1 | Complete fund recording | 100% of received payments are recorded with type, amount, proof, and status; recaps reconcile with bank receipts |
| G-2 | Automatic deadline enforcement | 0 new registrations accepted after the deadline on any channel (web or GForm) |
| G-3 | Rule-based refunds | Every cancellation is decided by the H-14/H-7 rules automatically, with an audit record |
| G-4 | Transportation control | Every transport section has a PIC, capacity, price, and an always-current passenger list |
| G-5 | Easy payment proof | A parent can complete registration + upload proof in under 5 minutes from a phone; an admin can verify a proof in under 1 minute |
| G-6 | Role separation | Master, Admin, Suster, and User see only their own UI and can only perform their own actions |
| G-7 | Automatic recaps | Master data, Suster, transport, and fund recaps are generated from live data in under 5 seconds |

**Non-goals (MVP):** payment gateway integration, automatic bank-statement matching, WhatsApp
API automation (reminders beyond link + in-app badge are Phase 2), offline mode, full accounting
software.

---

## 4. Personas & Roles

| Role | Who | Summary of capabilities |
|---|---|---|
| **Master** | Event director / lead committee | Everything: master data, users, rules, all reports, overrides |
| **Admin** | Committee member (registration / finance / transport) | Manage registrations, verify payments, process refunds, manage transport sections, view recaps, open/close registration |
| **Suster** | Sister who helps her community register | Register participants on behalf of others; view her own registrants and their payment status |
| **Transport PIC** ("orang transport") | Coordinator of one transport section | View passenger list of own section, mark boarding, view passenger payment status |
| **User** | Participant or parent | Register, pay, upload proof, cancel, view own status, join WA group |
| **Public visitor** | Anybody | Browse camps, prices, and contact persons |

### Permissions matrix

| Capability | Master | Admin | Suster | Transport PIC | User | Public |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Browse camps & prices | Y | Y | Y | Y | Y | Y |
| Self-register a participant | Y | Y | Y | Y | Y | — |
| Register on behalf of someone (proxy) | Y | Y | Y | — | — | — |
| Manage own registration / cancel | Y | Y | Y | Y | Y (own) | — |
| Upload payment proof | Y | Y | Y | Y | Y (own) | — |
| Verify / reject payments | Y | Y | — | — | — | — |
| Process refunds | Y | Y | — | — | — | — |
| View Suster recap | Y | Y | own only | — | — | — |
| View transport passenger list | Y | Y | — | own section | — | — |
| Mark boarding | Y | Y | — | own section | — | — |
| Open/close registration (manual override) | Y | Y | — | — | — | — |
| Manage master data (camps, regions, CPs, sections) | Y | partial* | — | — | — | — |
| Manage user accounts | Y | — | — | — | — | — |
| View all recaps & exports | Y | Y | — | — | — | — |
| View audit log | Y | Y (read) | — | — | — | — |

\* Admin can manage transport sections and contact persons but not camps, pricing rules, or accounts (final split TBD by the committee).

---

## 5. Business Rules

| ID | Rule |
|---|---|
| BR-01 | **Base camp price (HPP):** Siswa SD **Rp350.000**, SMP **Rp250.000**, Mahasiswa **Rp350.000**. (SMA pricing not stated in the minutes — see OQ-6.) |
| BR-02 | **Transport fee** = transport cost + **markup**, configured **per section**. Markup percentage TBD (OQ-3). |
| BR-03 | **Payment types:** DP, Early Bird, Full, Transportation (extends the existing enum `DP, Full, Transportation, CancelFull, CancelDP, CancelTransportation, NotPaid` — see [Documentation 02](../Documentations/02-Data-Model.md)). |
| BR-04 | **DP** amount and due date TBD (OQ-1). |
| BR-05 | **Early-bird** discount % and window TBD (OQ-2). |
| BR-06 | **Cancellation & transport refund:** cancellation on/after **H-14** → transport fee **refundable**. Cancellation from **H-7** → transport fee **not refundable**. The window H-14…H-7 is an open question (OQ-4). |
| BR-07 | **Camp fee & DP refund** policy TBD — the minutes only regulate the transport fee (OQ-5). |
| BR-08 | Registration **closes automatically** at the camp deadline (both web and GForm channels); manual open/close only by Master/Admin with an audit record. |
| BR-09 | SD camp requires a **chaperone (pendamping)**; fee and ratio TBD (OQ-7); a chaperone can take a transport seat. |
| BR-10 | Every payment must have **exactly one proof of transfer**, reviewed by an admin. Status flow: `Pending → Verified → Success`, or `Pending → Rejected` (resubmission allowed). |
| BR-11 | One participant = one registration per camp. GForm imports must **deduplicate** (name + phone + email) and flag conflicts for admin resolution. *Web form (decided 2026-12-31): same name + same phone in the same camp is refused; siblings may share a phone number.* |
| BR-12 | Registrations made by a Suster are tagged with that Suster as **registrar**. |
| BR-13 | The **WA group invitation link** (per camp or region) is shown on the registration confirmation and on the user dashboard reminder. |

---

## 6. Key Definitions

- **Camp** — one event instance for one category (e.g., *Camping Rohani SD 2026*), with its own price, dates, regions, and registration deadline.
- **Region** — participant's home area (existing entity; e.g., Jakarta, Malang) used for CP assignment.
- **Contact Person (CP)** — committee member per region who receives transfers (has bank account fields today).
- **Section** — a transportation grouping (typically by region) with its own route, departure, price, capacity, and PIC. *This is a new entity in the target design.*
- **Suster** — a trusted registrar role (see §4).
- **Registrar** — the person/system that created the registration (self, Suster, Admin, GForm import).
- **D-day** — the first day of the camp. H-14 and H-7 count calendar days before D-day.

---

## 7. Functional Requirements

Priorities: **Must** (MVP / event-critical), **Should** (important, can follow shortly), **Could** (nice to have).

### Registration

**FR-01 — Browse camps & prices (public)**
Public visitors see the list of camps with category, dates, location, base price, open/closed
status, and the relevant contact persons.
*Actors:* Public. *Priority:* Must. *Source:* M-2, existing home page.
*Acceptance:* camps render with prices from master data; a closed camp is visibly marked and cannot be selected.

**FR-02 — Self-registration (web)**
A participant (or parent) registers: choose camp → region → fill personal data (name, age,
category, phone, email, parish, notes) → optionally choose a transport section → system computes
fees → registration + participant + payment placeholder are created in **one transaction**.
*Actors:* User. *Priority:* Must. *Source:* M-3, M-16.1.
*Acceptance:* valid submission creates one Participant, one Registration, one Payment (type `NotPaid`, status `Pending`); duplicate counters/IDs cannot occur under concurrent load; on success the user is taken to the payment page with the summary and WA group link.

**FR-03 — Registration via Suster (proxy)**
A Suster logs in and registers participants on behalf of others; the registration is tagged with
the Suster as registrar and appears in the Suster's own list.
*Actors:* Suster. *Priority:* Must. *Source:* M-13.
*Acceptance:* registrations created by a Suster show the Suster's name in admin lists; the Suster sees her own registrants' payment status but not other data.

**FR-04 — Chaperone (pendamping) for SD camp**
The system supports a "Chaperone" participant type for the SD camp: own registration fields,
own fee (TBD), optional transport seat, and a link between a chaperone and the SD
participant(s) they accompany (assigned by Admin if not self-selected).
*Actors:* User (parent), Admin. *Priority:* Must. *Source:* M-11.
*Acceptance:* a chaperone can be registered and listed separately; admin can associate a chaperone to one or more SD participants; both appear in recaps.

**FR-05 — GForm intake & import (hybrid)**
The existing registration Google Form stays in use. Its submissions (Sheets) are imported into
the database (scheduled Apps Script job or admin-triggered import), creating participants and
registrations with `Registrar = GForm`, deduplicating against existing records and flagging
conflicts for an admin.
*Actors:* System, Admin. *Priority:* Must. *Source:* M-3, M-10, M-16.
*Acceptance:* an imported row either (a) creates a new registration, (b) matches an existing one (skip), or (c) is flagged as conflict; the import is idempotent (re-running does not duplicate).

**FR-06 — Automatic registration closure**
Each camp has a registration deadline. At/after the deadline the system stops accepting new
registrations on the web automatically (server-side check, not only UI). For the GForm channel,
a scheduled Apps Script trigger closes the form at the same deadline (FR-20). Master/Admin can
manually reopen/close with an audit entry.
*Actors:* System, Master, Admin. *Priority:* Must. *Source:* M-5.
*Acceptance:* a request that tries to register after the deadline is rejected with a clear message; the GForm is closed by the script within the scheduled interval of the deadline; manual overrides are logged.

### Payment

**FR-07 — Pricing & fee calculation engine**
Fees are computed server-side from master data: camp base price by category (BR-01) + transport
section price (BR-02) − early-bird discount (BR-05). Users can never type their own price.
*Actors:* System. *Priority:* Must. *Source:* M-2, M-4.2.
*Acceptance:* the displayed and stored amounts always come from the engine; a test matrix of (category × section × discount) yields correct totals.

**FR-08 — Payments: DP, Early Bird, Full, Transport**
The payment page supports selecting a payment type (DP / Early Bird / Full / Transportation)
with the correct amount for the selected type, and records each transfer as its own Payment
record. The Google Apps Script transport-payment option (M-16.2) may create/confirm transport
payment records — the web app remains the source of truth.
*Actors:* User, System. *Priority:* Must. *Source:* M-4.1, M-4.2, M-16.2.
*Acceptance:* each payment type shows the correct amount; multiple payments for one registration are tracked per type; total paid vs total due is always visible.

**FR-09 — Payment proof upload (easy, mobile-friendly)**
Users upload a photo/screenshot of the transfer (camera or gallery, compressed on the client,
max 5 MB, JPG/PNG), see a progress indicator, and get a confirmation. If a payment was
rejected, the user may upload a new proof.
*Actors:* User. *Priority:* Must. *Source:* M-4.3, M-8.
*Acceptance:* upload completes on a mid-range phone in under 2 minutes; server validates type/size; the proof is stored outside `wwwroot` with a random filename; resubmission replaces the old proof and resets status to `Pending`.

**FR-10 — Payment verification & fund recording**
Admins get a verification queue: each payment with its proof (zoomable viewer), participant
name, amount, type, and claimed bank/CP. Admin approves (`Pending → Verified → Success`) or
rejects (`Pending → Rejected`) with an optional reason. Every action is recorded (who, when,
what) and all fund recaps update immediately.
*Actors:* Admin, Master. *Priority:* Must. *Source:* M-1, M-4.3.
*Acceptance:* no payment can reach `Success` without an admin action; rejected payments notify the user with the reason; verification history is stored.

**FR-11 — Cancellation & refund rules**
A user can request cancellation of a registration. The system evaluates the date against the
rules (BR-06, BR-07): it computes the transport refund (refundable if ≥ H-14, not refundable
if ≤ H-7, TBD in between), records the refund decision and amount, and marks the registration
cancelled. Admin processes/confirms the refund; refund records use the existing
`CancelTransportation`/`CancelDP`/`CancelFull` payment types.
*Actors:* User, Admin. *Priority:* Must. *Source:* M-6.
*Acceptance:* the refund decision is computed automatically from the cancellation date and D-day; admin cannot override the computed transport-refund rule (only the TBD window may be configurable once decided); every cancellation and refund is auditable.

### Transportation

**FR-12 — Transport per section, with PIC**
Master/Admin manage transport sections per camp: name, regions served, route/departure point and
time, capacity, price (= cost + markup), and assigned PIC. Participants pick a section at
registration (or admin assigns). Each section has its own passenger list, separated from other
sections, with payment status per passenger. The PIC sees only their own section and can mark
boarding on D-day.
*Actors:* Master, Admin, Transport PIC, User. *Priority:* Must. *Source:* M-12.2, M-14.
*Acceptance:* recaps and lists are always split per section; a section at capacity blocks further selection (with overflow handled by admin); PIC actions are limited to their section.

### Lists & recaps

**FR-13 — Participant lists**
Filterable, sortable, exportable list of all participants per camp: name, category, region,
section, transport seat, payment status, registrar, chaperone link.
*Actors:* Master, Admin. *Priority:* Must. *Source:* M-15.
*Acceptance:* filters (camp, region, section, payment status) combine correctly; export to CSV/Excel.

**FR-14 — Automatic recaps: master data, Suster, transport, funds**
Dashboard recaps generated live from the database:
- **Master recap** — camps, regions, CPs, sections, users, registration open/close states.
- **Suster recap** — registrations per Suster with payment status.
- **Transport recap** — per section: capacity, filled seats, paid/unpaid transport fees, revenue vs cost+markup.
- **Fund recap** — total collected per payment type and per camp/region/CP, pending verification queue, refunds issued.
*Actors:* Master, Admin (Suster: own data only). *Priority:* Must. *Source:* M-1, M-12, M-12.1.
*Acceptance:* recaps refresh from live data (no manual spreadsheets); transport recap is separated per section (answers M-12.1); export supported (FR-19).

### Roles, reminders, admin

**FR-15 — Role-based UI**
Distinct layouts for Master, Admin, Suster, and User: navigation, menu items, and data scope per
role per the permissions matrix in §4.
*Actors:* All. *Priority:* Must. *Source:* M-9.
*Acceptance:* a role cannot see pages outside its matrix (server-side enforcement, not only hidden links).

**FR-16 — WA group link & reminder**
The WA group invitation link (per camp or region) is shown on the registration confirmation
screen and as a "not joined yet" reminder on the user dashboard. Phase 2 may add a scheduled
Apps Script reminder message before D-day.
*Actors:* User, System. *Priority:* Should. *Source:* M-7.
*Acceptance:* link appears immediately after registration and on the dashboard; admins can configure the link per camp/region.

**FR-17 — Authentication & user management**
Accounts for Master, Admin, Suster (and optional Transport PIC). Public users register without
an account (their registration code + phone is their access). Password policy, session
timeouts, and account management by Master. All admin pages are protected.
*Actors:* Master, System. *Priority:* Must. *Source:* M-9, existing security findings.
*Acceptance:* unauthenticated access to any admin page redirects to login; role checks are server-side; Master can create/disable accounts.

**FR-18 — Audit trail**
Append-only log of sensitive actions: registration open/close, payment verification/rejection,
refunds, imports, user management, rule changes.
*Actors:* System, Master, Admin. *Priority:* Should. *Source:* M-1, M-5.
*Acceptance:* every sensitive action stores actor, timestamp, action, and affected record id.

**FR-19 — Export**
CSV/Excel export for participant lists and all recaps.
*Actors:* Master, Admin. *Priority:* Should. *Source:* M-12, M-15.

**FR-20 — GForm auto-close & Apps Script transport payment (hybrid)**
A Google Apps Script project bound to the event's Sheet/Form: (a) closes the GForm at the
registration deadline, (b) optionally automates transport-payment records/confirmations
(M-16.2), (c) runs the scheduled import into the web app (FR-05).
*Actors:* System. *Priority:* Should. *Source:* M-5, M-16.2.
*Acceptance:* the script runs on a schedule; its actions are logged and its writes are
idempotent; the web app validates everything the script sends.

---

## 8. Non-Functional Requirements

| ID | Area | Requirement |
|---|---|---|
| NFR-01 | Security | Authentication + role authorization on all admin/sensitive pages; fix the known vulnerabilities in [Documentation 07](../Documentations/07-Security-Hardening.md) (path traversal, plaintext credentials, unprotected admin logs) before going live |
| NFR-02 | Security | Server-side validation for all uploads (type, size, random names, stored outside `wwwroot`) |
| NFR-03 | Security | Rate limiting on public forms (registration, payment proof) |
| NFR-04 | Security | Secrets (DB password, Apps Script keys) never in the repository |
| NFR-05 | Usability | Indonesian UI, mobile-first forms, large buttons, clear error messages — target users include non-technical parents |
| NFR-06 | Performance | Public pages < 3 s on 3G; recaps generated < 5 s |
| NFR-07 | Reliability | Registration saved atomically (transaction); no duplicate IDs under concurrent load |
| NFR-08 | Data | Daily MySQL backup; import processes are idempotent |
| NFR-09 | Maintainability | Business logic in a service layer (not inline in Razor pages); unit tests for the pricing and refund rules |
| NFR-10 | Auditability | Sensitive actions logged per FR-18; payment proofs retained until event closure + 30 days |

---

## 9. Target Architecture (Hybrid)

The meeting (M-16) suggested a hybrid: a custom website for registration + Google Apps Script
for transport payment. The recommended target keeps the existing ASP.NET Core app as the
**source of truth** and treats GForm/Sheets/Apps Script as helper channels.

| Option | Description | Verdict |
|---|---|---|
| **A (recommended)** | ASP.NET Core web app = master data + registration + payment + verification + transport + recaps. Existing GForm/Sheets = intake channel imported via Apps Script. Apps Script also closes the form at deadline and assists transport payments. | Best fit: meets all FRs, keeps the GForm the community already knows, centralizes funds recording |
| B | GForm/Sheets primary; website is only a viewer. | Does not solve fund recording, proof viewing, or refund rules; rejected |
| C | Fully custom website; drop the GForm. | Simpler architecture but ignores M-3/M-10 (community wants to keep the GForm) |

```mermaid
flowchart LR
    subgraph Channels["Registration channels"]
        WEB["CampingRohani web app (custom website)"]
        GF["Google Form (existing)"]
    end
    subgraph GCloud["Google Workspace"]
        SH["Google Sheets (responses)"]
        AS["Google Apps Script<br/>(import, auto-close, transport payment)"]
        GF --> SH --> AS
    end
    APP["ASP.NET Core web app<br/>(source of truth)"]
    DB[("MySQL database")]
    WEB --> APP --> DB
    AS -->|idempotent import API / shared DB| APP
    subgraph Actors
        M["Master / Admin"]
        S["Suster"]
        U["User / Parent"]
        T["Transport PIC"]
    end
    M --> APP
    S --> APP
    U --> APP
    T --> APP
```

Integration details live in [Documentations/04-Google-Forms-Sheets-Apps-Script-Integration.md](../Documentations/04-Google-Forms-Sheets-Apps-Script-Integration.md).

---

## 10. Use Cases & Flowcharts

Each use case has its own Mermaid flowchart in the [Flowcharts](../Flowcharts/README.md) folder.

| Use case | File |
|---|---|
| UC-01 Participant self-registration (web) | [UC-01-Participant-Self-Registration.md](../Flowcharts/UC-01-Participant-Self-Registration.md) |
| UC-02 Registration via Suster (proxy) | [UC-02-Registration-via-Suster.md](../Flowcharts/UC-02-Registration-via-Suster.md) |
| UC-03 Chaperone (pendamping) registration | [UC-03-Chaperone-Registration.md](../Flowcharts/UC-03-Chaperone-Registration.md) |
| UC-04 Payment (DP / Early Bird / Full / Transport) + proof upload | [UC-04-Payment-and-Proof-Upload.md](../Flowcharts/UC-04-Payment-and-Proof-Upload.md) |
| UC-05 Payment verification & fund recording | [UC-05-Payment-Verification-and-Fund-Recording.md](../Flowcharts/UC-05-Payment-Verification-and-Fund-Recording.md) |
| UC-06 Cancellation & refund (H-14 / H-7 rules) | [UC-06-Cancellation-and-Refund.md](../Flowcharts/UC-06-Cancellation-and-Refund.md) |
| UC-07 Automatic registration closure | [UC-07-Automatic-Registration-Closure.md](../Flowcharts/UC-07-Automatic-Registration-Closure.md) |
| UC-08 Transport per section (PIC, capacity, passenger list) | [UC-08-Transport-per-Section.md](../Flowcharts/UC-08-Transport-per-Section.md) |
| UC-09 Recaps & reports (master, suster, transport, funds) | [UC-09-Recaps-and-Reports.md](../Flowcharts/UC-09-Recaps-and-Reports.md) |
| UC-10 WA group link & reminder | [UC-10-WhatsApp-Group-Reminder.md](../Flowcharts/UC-10-WhatsApp-Group-Reminder.md) |
| UC-11 Master data & user management | [UC-11-Master-Data-and-User-Management.md](../Flowcharts/UC-11-Master-Data-and-User-Management.md) |
| UC-12 GForm / Sheets / Apps Script integration | [UC-12-GForm-Sheets-AppsScript-Integration.md](../Flowcharts/UC-12-GForm-Sheets-AppsScript-Integration.md) |

---

## 11. Phases & Priorities

| Phase | Content | Rationale |
|---|---|---|
| **0 — Security (blocker)** | Authentication + roles, protect `/admin/logs`, fix path traversal, remove plaintext credentials | Cannot expose admin features safely; see [Documentation 07](../Documentations/07-Security-Hardening.md) |
| **1 — MVP (Must FRs)** | FR-01…FR-04, FR-06…FR-15, FR-17 | The event-critical flows: registration, payment + proof, verification, refunds, transport sections, recaps, role UIs |
| **2 — Hybrid & convenience** | FR-05, FR-16, FR-18, FR-19, FR-20 | GForm import + auto-close, WA reminders, audit, exports, Apps Script transport payment |

---

## 12. Open Questions (to be answered before build)

| ID | Question | Options / notes |
|---|---|---|
| OQ-1 | DP amount and due date | e.g., 50% within 7 days? |
| OQ-2 | Early-bird discount % and window | e.g., 10% before date X? |
| OQ-3 | Transport markup % per section | cost + markup = section price (BR-02) |
| OQ-4 | Refund rule for the window **H-14 … H-7** | full / partial (50%) / none — minutes only define the two endpoints (BR-06) |
| OQ-5 | Camp fee & DP refund policy | minutes only regulate the transport fee (BR-07) |
| OQ-6 | SMA pricing | codebase lists a combined "SMP-SMA" camp; minutes only state SD/SMP/Mahasiswa |
| OQ-7 | Chaperone fee & ratio (1 chaperone : N children) | |
| OQ-8 | Registration deadline date per camp | needed for FR-06/FR-20 |
| OQ-9 | WA group link(s) — one per camp or per region? | needed for FR-16 |
| OQ-10 | GForm ↔ DB sync: source of truth and frequency | web app is source of truth per this PRD; sync hourly/daily? |
| OQ-11 | Payment channel — per-CP bank accounts (existing) or one central account? | affects FR-08/FR-10 |
| OQ-12 | Do public users need accounts, or access via registration code + phone? | PRD assumes code + phone |

---

## 13. Acceptance Plan (Definition of Done)

The PRD is considered **approved** when:

1. Every meeting point (M-1…M-16) is mapped to at least one FR — see the table in §2.
2. The committee answers the open questions in §12 (or explicitly accepts the defaults marked TBD).
3. The 12 use-case flowcharts ([Flowcharts](../Flowcharts/README.md)) are reviewed and signed off.
4. The role/permission matrix (§4) is confirmed by the Master.
5. Development then proceeds by phase (§11), with each FR's acceptance criteria as its test cases.

---

## 14. Appendix A — Meeting Minutes (raw, as provided)

> 1. Ineffectiveness of the CP ⇒ for administration and fund data collection ⇒ data recording is
>    not significant / not fully recorded.
> 2. Base camp price (HPP): Siswa 350, SMP 250, Mahasiswa 350; transport is marked up.
> 3. All data collection uses the existing GForm. All data from the GForm is sufficient.
> 4. Concerns: (1) DP payment, (2) early-bird payment, (3) ineffective to open/view payment proofs.
> 5. GForm cannot close automatically.
> 6. On D-day many people can still cancel: (1) until H-14 the transport fee can be refunded,
>    (2) from H-7 the transport fee can no longer be refunded.
> 7. Parents forget to join the WA group.
> 8. Difficulty uploading payment proof.
> 9. Output: UI must differ for Master, Admin, and User.
> 10. Keep the registration GForm.
> 11. There is a chaperone (*pendamping*) for the SD camp.
> 12. Feature to automatically view master data, Suster, and transport recaps:
>     (1) why not separated per transport? (2) transport people.
> 13. Some people register through a Suster.
> 14. Transport separated per section.
> 15. Participant list.
> 16. Hybrid suggestion for the website: (1) a custom website for registration, (2) Google
>     Apps Script for transport payment.

---

*End of PRD v0.1 — draft for approval.*
