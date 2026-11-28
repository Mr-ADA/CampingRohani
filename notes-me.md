# Camping Rohani — Codebase Analysis & Improvement Plan

A web application for managing camping (religious camp) registrations: visitors browse camps,
pick a region, register as a participant, choose a contact person, and submit a payment.

> This document is a **read-only analysis** of the current source code. It explains how the app
> is organized, how the request flow works, what is good, what is fragile, and where the
> security vulnerabilities are — so you can plan the next refactoring steps.

---

## 1. Technology Stack

| Area        | Choice |
|-------------|--------|
| Language    | C# 12 / .NET 8 (`net8.0`) |
| Web framework | ASP.NET Core **Razor Pages** (page-centric MVC) |
| ORM         | Entity Framework Core 8 + Pomelo MySQL provider |
| Database    | MySQL (`app_data`), migrations via EF Core |
| Frontend    | Bootstrap 5, Feather Icons, jQuery, plain CSS/JS in `wwwroot` |
| Hosting config | `appsettings.json`, `launchSettings.json` |

There is **no** authentication library (no ASP.NET Identity), **no** service/repository layer,
and **no** API/controller layer — everything is Razor Pages.

---

## 2. Directory & Segmentation (UI / Controller / Backend)

### 2.1 Project layout

```
CampingRohani/
├── CampingRohani.sln                  # Solution
├── appsettings.json                   # Config (DB conn string, no password here)
├── appsettings.Development.json       # Config (DB password — see §5.3)
├── wwwroot/                           # ⚠ orphan/leftover folder (only css/site.css)
│
└── CampingRohani/                     # The actual web project
    ├── Program.cs                     # Startup / DI / pipeline
    ├── appsettings*.json              # Config copies
    ├── Pages/                         # ── UI + Controller (Razor Pages) ──
    │   ├── _ViewImports.cshtml        # Razor usings + tag helpers
    │   ├── _ViewStart.cshtml          # Default layout
    │   ├── Shared/_Layout.cshtml      # Master layout (nav, footer, CSS/JS)
    │   ├── Index.cshtml(.cs)          # Home: camps + contact search
    │   ├── RegistrationPage.cshtml(.cs)  # Participant registration form
    │   ├── PaymentPage.cshtml(.cs)    # Payment confirmation form
    │   ├── Error.cshtml(.cs)          # Error page
    │   ├── Privacy.cshtml(.cs)        # Privacy placeholder
    │   └── Admin/Logs.cshtml(.cs)     # ⚠ unprotected log viewer
    │
    ├── Model/                         # ── Backend: domain entities ──
    │   ├── Camp.cs, Region.cs, ContactPerson.cs
    │   ├── Participant.cs, Registration.cs
    │   ├── RegistrationContactPerson.cs (junction)
    │   ├── Payment.cs, PaymentStatus.cs, PaymentType.cs
    │   └── CampCounter.cs
    │
    ├── Data/                          # ── Backend: persistence ──
    │   ├── CampingRohaniContext.cs    # DbContext + EF mappings
    │   └── DatabaseSeeder.cs          # Dev seed data
    │
    ├── Helper/                        # ── Backend: business utilities ──
    │   ├── ClsCommon.cs               # ID generation, contact-person assignment
    │   └── ClsHelper.cs               # Custom file logging
    │
    ├── Middleware/
    │   └── ErrorLoggingMiddleware.cs  # Logs unhandled exceptions
    │
    ├── Migrations/                    # EF Core migrations + model snapshot
    ├── wwwroot/                       # Static assets (css/, js/, lib/, assets/)
    └── Properties/launchSettings.json # Dev URLs & env
```

### 2.2 How the layers map to "UI / Controller / Backend"

Razor Pages combines the controller and view into one folder. Map it like this:

| Layer      | Files | Responsibility |
|------------|-------|----------------|
| **UI (View)** | `Pages/**/*.cshtml`, `Pages/Shared/_Layout.cshtml`, `wwwroot/css`, `wwwroot/js`, `wwwroot/assets` | HTML markup, layout, styling, client-side JS |
| **Controller** | `Pages/**/*.cshtml.cs` (the `PageModel` classes) | Handle GET/POST, bind form data, orchestrate logic, return views/redirects |
| **Backend / Data** | `Model/`, `Data/`, `Helper/`, `Migrations/` | Domain entities, DbContext, migrations, seeding, business helpers |
| **Cross-cutting** | `Program.cs`, `Middleware/`, `appsettings*.json` | DI wiring, pipeline, logging, configuration |

**Key concept:** in this project the `.cshtml.cs` "code-behind" is the *controller*, and the
`.cshtml` is the *view*. There is no separate MVC `Controllers/` folder and no Web API.

---

## 3. The Flow of the Web Application

### 3.1 Startup (`Program.cs`)

1. Register Razor Pages and the `CampingRohaniContext` (MySQL).
2. Add `ErrorLoggingMiddleware`.
3. **Seed the database synchronously on every startup** via `seeder.SeedAsync().Wait()`.
4. In non-Development: `UseExceptionHandler("/Error")` + HSTS.
5. `UseHttpsRedirection → UseStaticFiles → UseRouting → UseAuthorization → MapRazorPages`.

### 3.2 Page-by-page flow

**Home (`/` → `Index.cshtml.cs`)**
- `OnGetAsync` loads all contact persons (with region) and all camps.
- A `SearchRegion` query parameter is *supposed* to filter contacts, but the filtered
  `contactQuery` is **never used** (see §4). The page renders event cards and a WhatsApp
  contact list.

**Registration (`/RegistrationPage?campId=N`)**
- GET loads camps + regions for the selected camp.
- POST (`OnPostAsync`) does **everything inline**:
  1. Validate camp + region.
  2. Generate `registrationId` (`ClsCommon.GenerateRegistrationCode`).
  3. Assign a contact person (`AssignContactPerson` — least-loaded by region).
  4. Create `Participant` (with a manually computed running `IdNum`).
  5. Create a placeholder `Payment` (amount 0, `NotPaid`, `Pending`).
  6. Create `RegistrationContactPerson` and `Registration`.
  7. `SaveChangesAsync` three times (participant, then registration).
  8. Redirect to `/PaymentPage?registrationId=...`.

**Payment (`/PaymentPage?registrationId=...`)**
- GET loads the registration (participant + camp) and the participant's region contacts.
- The form collects a transfer amount, selected contact person, notes, and a proof image.
- ⚠ **`OnPostAsync` is empty** — submitting the form does **not** save anything. The payment
  flow is unfinished (see §4).

**Admin logs (`/admin/logs`)**
- Lists log files from disk and displays the selected file's content.
- ⚠ No authentication/authorization (see §5.1).

### 3.3 Data model relationships (EF Core)

- `Camp 1—N Region 1—N ContactPerson`
- `ContactPerson N—M Registration` via `RegistrationContactPerson` (junction)
- `Participant 1—1 Registration`
- `Registration 1—0..1 Payment`
- `Camp 1—N Registration`
- `CampCounter` — a "running number" table for generating sequential codes.

---

## 4. Structure Assessment — What to Improve for Maintainability

### 4.1 What is already reasonable

- Clear **separation of Model / Data / Helper / Pages** folders at the top level.
- EF Core **migrations are tracked** in the repo (good for schema versioning).
- `AsNoTracking()` is used on read-only queries (good practice).
- A custom logging helper and error middleware exist (intent is good).
- `.gitignore` excludes `bin/`, `obj/`, `*.user`, and local config.

### 4.2 Problems and concrete improvements

| # | Problem | Location | Suggested fix |
|---|---------|----------|---------------|
| 1 | **Business logic lives in PageModels** — registration, ID generation, contact assignment all inline in `RegistrationPageModel.OnPostAsync` | `Pages/RegistrationPage.cshtml.cs` | Introduce a **service layer** (`Services/RegistrationService`, `IPaymentService`) so logic is testable and reusable. |
| 2 | **`ClsCommon` is manually instantiated** (`new ClsCommon(context)`) instead of injected | `RegistrationPage.cshtml.cs:20` | Register it in DI (`builder.Services.AddScoped<ClsCommon>()`) and inject via constructor. |
| 3 | **ID generation is not atomic** — reads max running number then writes `+1` with no transaction/lock → duplicate IDs under concurrency | `Helper/ClsCommon.cs`, `RegistrationPage.cshtml.cs:146-180` | Use a DB sequence, or wrap read+increment in a transaction with a unique index as a safety net. |
| 4 | **`CampCounter` is used for 3 different counters** via three `DbSet`s pointing to the same CLR type | `Data/CampingRohaniContext.cs:15-17` | Use separate entity types/tables (`RegistrationCounter`, `PaymentCounter`, `ParticipantCounter`) or a single counter table with a `CounterType` column. |
| 5 | **One-to-one `Registration↔Payment` is declared on both sides** (`Registration.PaymentId` and `Payment.RegistrationId`), producing EF warning "separated into two relationships" | `Model/Registration.cs:14`, `Model/Payment.cs:12`, `CampingRohaniContext.cs:113-119`, `seeder-output.log:2-15` | Pick **one** FK side. Keep `Payment.RegistrationId` as the FK; remove `Registration.PaymentId` (or vice-versa) and re-migrate. |
| 6 | **Model / migrations / live DB are out of sync** — snapshot has `ContactPerson.CampId` that the model no longer has; live DB `camps` table still has `RegionId` (see `seeder-error.log:3`) | `Model/ContactPerson.cs`, `CampingRohaniContextModelSnapshot.cs:106`, `seeder-error.log` | Reconcile: regenerate a clean migration, then apply it (or drop/recreate the dev DB). The current DB is **not** aligned with the latest migrations. |
| 7 | **Seeding blocks startup** with `.Wait()` and rethrows — and runs in *every* environment, not just Development | `Program.cs:32-46` | Use `seeder.SeedAsync().GetAwaiter().GetResult()` only if you must block, or better `await` in a startup `async Main`; gate seeding behind `app.Environment.IsDevelopment()`. |
| 8 | **Search feature is broken** — the filtered query is computed but never assigned/used | `Pages/Index.cshtml.cs:27-46` | Apply `contactQuery` to the final `ContactPersons` load, or remove the dead code. |
| 9 | **`async void` handlers** — exceptions are not observed/awaitable | `Pages/PaymentPage.cshtml.cs:41,77` | Change to `async Task`. |
| 10 | **Payment flow is unfinished** — empty `OnPostAsync`, no server-side file handling | `Pages/PaymentPage.cshtml.cs:77-80` | Implement the POST handler with validation, file upload, and payment status update. |
| 11 | **Null-reference risks** — `Registration.Payment` is not `.Include`d so `Payment.Status` can throw; `Participant` can be null then `.RegionId` throws | `Pages/PaymentPage.cshtml.cs:56,66` | Include `Payment`, null-check `Participant`, and use `??` fallbacks. |
| 12 | **Custom logging reimplements `ILogger`** — uses reflection `StackTrace` (needs PDBs, expensive) and file I/O with a global lock | `Helper/ClsHelper.cs` | Use built-in `ILogger<T>` + a proper logging provider (Serilog/Seq) for structured, async logging. |
| 13 | **Magic strings & inconsistent naming** — `registrationId` lowercase property, `PaymentType` enum used as raw int in DB, hard-coded date/codes | across files | Centralize constants; name properties with PascalCase; store enums as strings for readability. |
| 14 | **Duplicate static assets references** — `site.js` loaded twice; `CampingRohani.styles.css` referenced; stray root-level `wwwroot/` folder | `Pages/Shared/_Layout.cshtml:53,57`, repo root `wwwroot/` | Remove the duplicate script tag and the orphan root `wwwroot`. |
| 15 | **No tests** — no unit/integration test project | repo | Add `xUnit` tests, at minimum for ID generation and registration service. |
| 16 | **`.github/workflows` is empty** | `.github/workflows/` | Add CI (build + test) and optionally CD. |

---

## 5. Vulnerabilities (Security)

### 5.1 🔴 Critical — Unprotected admin log page

`Pages/Admin/Logs.cshtml.cs` exposes `/admin/logs` with **no authentication or authorization**.
Anyone on the internet can open the page and read server logs containing full stack traces,
file paths, method names, and internal details.

**Fix:** add authentication (ASP.NET Identity / simple auth) and an `[Authorize(Roles="Admin")]`
policy. At minimum protect the route.

### 5.2 🔴 Critical — Path traversal in log file reading

`Logs.cshtml.cs` passes the `selectedLog` query string directly to
`ClsHelper.ReadLogFile`, which does `Path.Combine(LogDirectory, fileName)` with no sanitization:

```csharp
// Logs.cshtml.cs
SelectedLogContent = ClsHelper.ReadLogFile(selectedLog) ?? "Log file not found";
// ClsHelper.cs
string filePath = Path.Combine(LogDirectory, fileName);
```

A request like `?selectedLog=..\..\appsettings.json` (or `..\..\..\...`) can read **any file
the app process can access**, including `appsettings.json` with the database connection string.

**Fix:** validate the filename (`Path.GetFileName()`, reject separators/`..`), and restrict to
the log directory only.

### 5.3 🔴 High — Plaintext database credentials

`appsettings.Development.json` contains the MySQL password in plaintext:

```
"DefaultConnection": "Server=localhost;Port=3306;Database=app_data;Uid=root;Pwd=***;"
```

Even though it is `.gitignore`d, it is committed-sensitive in spirit and exposed if the file
leaks (see §5.2). The production `appsettings.json` uses `root` with **no password**.

**Fix:** use **User Secrets** in dev and environment variables / a secrets manager in production.
Never commit credentials. Consider a dedicated, least-privilege DB account.

### 5.4 🔴 High — No authentication/authorization anywhere

The entire app (including any future admin screens) has no identity system. Combined with §5.1
there is no concept of "admin" vs "public user".

**Fix:** introduce authentication and role-based authorization for admin/back-office features.

### 5.5 🟠 Medium — No rate limiting / anti-abuse on forms

Registration and payment forms have no rate limiting, CAPTCHA, or throttling. They can be
spammed, which both pollutes data and exhausts the running-number sequence (and DB).

**Fix:** add rate limiting middleware (`.NET 8` has built-in `AddRateLimiter`) and/or a CAPTCHA
on the public forms.

### 5.6 🟠 Medium — File upload without server-side validation

The payment form accepts `enctype="multipart/form-data"` and a `file` input; validation is
**client-side only** (5 MB, `image/*`). The server `OnPostAsync` is empty, so nothing is saved
today — but the moment it is implemented it becomes a classic upload risk (arbitrary file type,
oversized files, path traversal in filename, stored XSS via crafted image).

**Fix:** when implementing, validate on the server: content type + extension allow-list, size
limit, random-generated filenames, and store outside `wwwroot` (or serve via a controller that
sets a safe `Content-Type`).

### 5.7 🟠 Medium — Information disclosure via logs + readable codes

- Logs (via `/admin/logs` + path traversal) leak stack traces and internal paths.
- Registration/payment IDs are predictable (`CampCode + running number`, `ddMMyyyy + running
  number`), which allows enumeration of other participants' registrations.

**Fix:** redact sensitive data from logs; use non-sequential identifiers (GUIDs) if you need
unlinkability, or accept the sequential IDs but never rely on them as a security boundary.

### 5.8 🟡 Low — Data integrity under concurrency

The `OrderByDescending(...).FirstOrDefault()` + `+1` pattern for participant/payment/counter
IDs is a race condition: two simultaneous registrations can get the same `IdNum`. With a unique
index missing on those columns, duplicate IDs are possible.

**Fix:** unique indexes + transactional counters (see §4.2 #3).

### 5.9 Notes (things that are *okay*)

- **SQL injection:** the search uses `EF.Functions.Like` with a parameterized value — safe.
- **XSS in views:** Razor HTML-encodes `@Model.*` output by default — safe, provided you never
  add `@Html.Raw(...)` on user input.
- **Anti-forgery:** Razor Pages auto-validates antiforgery tokens on POST; the plain
  `<form method="post">` elements still get the token injected by the Form Tag Helper. Verify
  this stays intact if you later switch to AJAX/`fetch`.

---

## 6. Recommended Next Steps (priority order)

1. **Stop the bleeding (security):**
   - Protect `/admin/logs` with authentication/authorization.
   - Fix the path traversal in `ReadLogFile`.
   - Remove plaintext credentials → User Secrets / env vars.

2. **Fix the database drift:** regenerate a clean migration and reconcile the live MySQL schema
   (the seeder currently fails because `camps.RegionId` is stale).

3. **Fix the data model:** resolve the double-sided `Registration↔Payment` FK and the
   `CampCounter` triple-`DbSet` confusion.

4. **Extract a service layer** for registration/payment/ID generation; inject `ClsCommon` via DI.

5. **Make IDs concurrency-safe** (transaction + unique index).

6. **Implement the payment POST handler** with full server-side validation and file upload.

7. **Fix the small correctness bugs:** search filter, `async void`, null-reference guards,
   duplicate script tag, orphan `wwwroot`.

8. **Add tests + CI** (`.github/workflows`) and switch logging to `ILogger`/Serilog.

---

## 7. Quick Reference — Files Most Likely to Change Next

| Goal | File |
|------|------|
| Secure admin logs | `Pages/Admin/Logs.cshtml.cs`, `Program.cs` |
| Fix path traversal | `Helper/ClsHelper.cs` (`ReadLogFile`) |
| Fix credentials | `appsettings.Development.json`, `appsettings.json` |
| Reconcile DB/migrations | `Migrations/`, `Data/CampingRohaniContext.cs` |
| Fix FK / counter model | `Model/Registration.cs`, `Model/Payment.cs`, `Model/CampCounter.cs`, `CampingRohaniContext.cs` |
| Refactor registration logic | `Pages/RegistrationPage.cshtml.cs` → new `Services/` |
| Implement payment | `Pages/PaymentPage.cshtml.cs` |
| Fix search | `Pages/Index.cshtml.cs` |
| Logging | `Helper/ClsHelper.cs` → `ILogger`/Serilog |
