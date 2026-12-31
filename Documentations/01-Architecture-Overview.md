# 01 — Architecture Overview

## 1. Technology stack (current)

| Area | Choice | Evidence |
|---|---|---|
| Language | C# 12 / .NET 8 (`net8.0`) | `CampingRohani/CampingRohani.csproj` |
| Web framework | ASP.NET Core **Razor Pages** (page-centric) | `Program.cs` → `MapRazorPages()` |
| ORM | Entity Framework Core 8 + Pomelo MySQL provider | `Microsoft.EntityFrameworkCore` 8.0.0, `Pomelo.EntityFrameworkCore.MySql` 8.0.0 |
| Database | MySQL (`app_data`), EF Core migrations | `appsettings.json`, `Migrations/` |
| Frontend | Bootstrap 5, Feather Icons, jQuery, plain CSS/JS | `wwwroot/` |
| Auth | **None** (no ASP.NET Identity) | `Program.cs` — `UseAuthorization()` with no auth services |

## 2. Project layout

```
CampingRohani/
├── CampingRohani.sln                  # Solution
├── appsettings.json                   # Config (DB connection string, no password here)
├── appsettings.Development.json       # ⚠ Dev config contains DB password (see Security doc)
├── notes-me.md                        # Earlier codebase analysis
├── PRD/  Flowcharts/  Documentations/ # Planning artifacts (this deliverable)
│
└── CampingRohani/                     # The web project
    ├── Program.cs                     # Startup / DI / pipeline
    ├── Pages/                         # ── UI + controller (Razor Pages) ──
    │   ├── _ViewImports.cshtml
    │   ├── _ViewStart.cshtml
    │   ├── Shared/_Layout.cshtml      # Master layout (nav, footer, CSS/JS)
    │   ├── Index.cshtml(.cs)          # Home: camps + contact search
    │   ├── RegistrationPage.cshtml(.cs)
    │   ├── PaymentPage.cshtml(.cs)
    │   ├── Error.cshtml(.cs)
    │   ├── Privacy.cshtml(.cs)
    │   └── Admin/Logs.cshtml(.cs)     # ⚠ Unprotected log viewer (Security doc)
    ├── Model/                         # ── Domain entities ──
    │   ├── Camp.cs  Region.cs  ContactPerson.cs
    │   ├── Participant.cs  Registration.cs  RegistrationContactPerson.cs
    │   ├── Payment.cs  PaymentStatus.cs  PaymentType.cs
    │   └── CampCounter.cs
    ├── Data/                          # ── Persistence ──
    │   ├── CampingRohaniContext.cs    # DbContext + mappings
    │   └── DatabaseSeeder.cs          # Dev seed (1 camp, 10 regions, 20 CPs)
    ├── Helper/                        # ── Utilities ──
    │   ├── ClsCommon.cs               # ID generation + CP assignment
    │   └── ClsHelper.cs               # Custom file logging
    ├── Middleware/
    │   └── ErrorLoggingMiddleware.cs  # Logs unhandled exceptions
    ├── Migrations/                    # EF Core migrations + snapshot
    ├── wwwroot/                       # css/, js/, lib/, assets/
    └── Properties/launchSettings.json
```

## 3. Layer mapping (UI / Controller / Backend)

Razor Pages merges controller and view into one folder:

| Layer | Files | Responsibility |
|---|---|---|
| **UI (View)** | `Pages/**/*.cshtml`, `Shared/_Layout.cshtml`, `wwwroot/**` | Markup, layout, styling, client-side JS |
| **Controller** | `Pages/**/*.cshtml.cs` (PageModel classes) | GET/POST handling, binding, orchestration |
| **Backend** | `Model/`, `Data/`, `Helper/`, `Migrations/` | Entities, DbContext, migrations, seeding, utilities |
| **Cross-cutting** | `Program.cs`, `Middleware/`, `appsettings*.json` | DI, pipeline, logging, configuration |

There is no `Controllers/` folder and no Web API today.

## 4. Current request flows

### 4.1 Startup (`Program.cs`)

1. Register Razor Pages + `CampingRohaniContext` (MySQL).
2. Add `ErrorLoggingMiddleware`.
3. **Seed the database synchronously on every startup** (`seeder.SeedAsync().Wait()`) — Open issue: blocking, runs in every environment.
4. Non-Development: `UseExceptionHandler("/Error")` + HSTS.
5. `UseHttpsRedirection → UseStaticFiles → UseRouting → UseAuthorization → MapRazorPages`.

### 4.2 Home (`/` → `Index.cshtml.cs`)

Loads all contact persons (with region) and all camps. A `SearchRegion` query parameter is
computed into a filtered query that is **never applied** (Open issue: broken search — the final
load ignores `contactQuery`).

### 4.3 Registration (`/RegistrationPage?campId=N`)

- GET: loads camps + regions for the selected camp.
- POST (`OnPostAsync`, everything inline):
  1. Validate on the server: camp accepts registrations, form fields (`Model/RegistrationInput.cs`),
     region, contact person available, and no duplicate name + phone in this camp. On any error the
     form is shown again with a message and the visitor's input.
  2. `ICounterService.NextRegistrationAsync` — `CampCode` + `-` + running number, e.g. `TGMH27-0001`.
  3. `ClsCommon.AssignContactPerson(regionId)` — least-loaded CP in region.
  4. Create `Participant` (running `IdNum` = max + 1).
  5. Create placeholder `Payment` (amount 0, `NotPaid`, `Pending`).
  6. Create `RegistrationContactPerson` + `Registration`.
  7. Three separate `SaveChangesAsync` calls — **not atomic** (Open issue).
  8. Grant this browser access to the registration (`IRegistrationAccess`), then redirect to
     `/PaymentPage?registrationId=...`.

### 4.4 Payment (`/PaymentPage?registrationId=...`)

- **Access check first (GET and POST):** without a valid `IRegistrationAccess` grant the visitor is
  redirected to Cek Pendaftaran (`/#cek`). See Security doc §2.1.
- GET: loads registration (participant + camp) and region contact persons; displays amount,
  status, and a proof-upload form.
- **POST (`OnPostAsync`) is empty** — submitting saves nothing (Open issue; the whole
  verification flow of PRD FR-08…FR-10 is missing).

### 4.5 Admin logs (`/admin/logs`)

Lists log files and displays the selected file's content. **No authentication** (Open issue,
Security doc §2.1) and **path traversal** risk (Security doc §2.2).

## 5. Known structural issues (summary)

Full list with fixes: [Developer Guide §5](05-Developer-Guide.md).

1. Business logic inline in PageModels — no service layer.
2. `ClsCommon` manually instantiated instead of DI.
3. Non-atomic ID generation (read-max + 1) — race condition.
4. `CampCounter` used for 3 different counters via three `DbSet`s on one table.
5. Double-sided `Registration↔Payment` 1:1 FK (EF warning).
6. Model / migrations / live DB out of sync (stale `camps.RegionId`, snapshot drift).
7. Seeding blocks startup and runs in all environments.
8. Broken region search on the home page.
9. `async void` handlers in `PaymentPage`.
10. Payment POST unimplemented.
11. Null-reference risks in `PaymentPage` (`Registration.Payment` not included).
12. Custom logging re-implements `ILogger`.
13. Magic strings, enum-as-int storage, inconsistent naming.
14. Duplicate static asset references; orphan root `wwwroot/`.
15. No tests; empty CI workflows.
16. No authentication/authorization anywhere.

## 6. Target architecture (hybrid, per PRD §9)

The meeting (M-16) agreed on a hybrid: a **custom website for registration** plus **Google Apps
Script for transport payment**, keeping the existing **Google Form** as an intake channel.

```mermaid
flowchart LR
    subgraph Channels["Registration channels"]
        WEB["CampingRohani web app<br/>(custom website, primary)"]
        GF["Google Form (existing)"]
    end
    subgraph GCloud["Google Workspace"]
        SH["Google Sheets<br/>(form responses)"]
        AS["Google Apps Script<br/>import · auto-close · transport payment"]
        GF --> SH --> AS
    end
    APP["ASP.NET Core web app<br/>(source of truth)"]
    DB[("MySQL")]
    WEB --> APP --> DB
    AS -->|idempotent import, validated| APP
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

Planned additions to reach the target:

| Addition | Purpose | PRD ref |
|---|---|---|
| `Services/` layer | Move registration, pricing, refund, import logic out of PageModels | FR-07, FR-11, NFR-09 |
| Authentication + roles | Master/Admin/Suster/Transport PIC accounts | FR-15, FR-17 |
| Admin area (`Pages/Admin/…`) | Verification queue, recaps, transport sections, users, audit | FR-10…FR-19 |
| `TransportSection` entity | Per-section transport with PIC, capacity, price | FR-12 |
| GForm import endpoint + Apps Script | Hybrid intake, auto-close, transport payments | FR-05, FR-20 |
| Tests (xUnit) | Pricing & refund rules, ID generation | NFR-09 |

Details: [Data Model](02-Data-Model.md) · [Integration](04-Google-Forms-Sheets-Apps-Script-Integration.md) ·
[Developer Guide](05-Developer-Guide.md).
