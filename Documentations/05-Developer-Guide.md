# 05 — Developer Guide

## 1. Prerequisites

| Tool | Version |
|---|---|
| .NET SDK | 8.x |
| MySQL Server | 8.x (local dev: MySQL Community / XAMPP / Docker) |
| EF Core tools | `dotnet tool install --global dotnet-ef` (8.0.x) |
| IDE | Visual Studio 2022 (recommended) or VS Code + C# Dev Kit |

## 2. Build & run

```powershell
# from the repository root (contains CampingRohani.sln)
dotnet restore
dotnet build

# run (uses appsettings.Development.json + launchSettings.json)
dotnet run --project CampingRohani
```

Dev URLs are defined in `CampingRohani/Properties/launchSettings.json`.
The app seeds sample data on startup when the `Camps` table is empty (`DatabaseSeeder`).

## 3. Configuration

- `appsettings.json` — production defaults. `DefaultConnection` currently points at
  `Server=localhost;Port=3306;Database=app_data;Uid=root;Pwd=...`.
- `appsettings.Development.json` — dev overrides. ⚠ contains a plaintext password (Security doc
  §2.3); move it to **User Secrets**:
  ```powershell
  dotnet user-secrets init --project CampingRohani
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=app_data;Uid=root;Pwd=***;"
  ```

## 4. EF Core migrations

```powershell
cd CampingRohani
dotnet ef migrations add <Name>
dotnet ef database update
dotnet ef migrations remove          # remove the last un-applied migration
dotnet ef migrations script          # preview SQL
```

⚠ **Current drift:** the model, the latest migration, and the live DB are not aligned
(`camps.RegionId` stale in DB; snapshot contains `ContactPerson.CampId` that the model no longer
has). Before adding features: reconcile with one clean migration, or drop/recreate the dev DB
(see [Data Model §4](02-Data-Model.md)).

## 5. Known-bug checklist (fix before Phase 1 — see notes-me.md)

| # | Bug / issue | File | Suggested fix |
|---|---|---|---|
| 1 | Unprotected admin log page | `Pages/Admin/Logs.cshtml.cs` | Auth + roles ([Security doc](07-Security-Hardening.md)) |
| 2 | Path traversal in log reading | `Helper/ClsHelper.cs` `ReadLogFile` | `Path.GetFileName` + directory confinement |
| 3 | Plaintext DB credentials | `appsettings.Development.json` | User Secrets / env vars |
| 4 | Payment POST is empty | `Pages/PaymentPage.cshtml.cs:77-80` | Implement FR-08…FR-10 (types, amount, proof upload, status) |
| 5 | Registration not atomic (3× `SaveChanges`) | `RegistrationPage.cshtml.cs` | Single transaction + unique indexes |
| 6 | ID race conditions (`max+1`, `CampCounter`) | `ClsCommon.cs` | Transactional counters + unique index |
| 7 | Double-sided `Registration↔Payment` FK | `Registration.cs`, `Payment.cs` | Keep `Payment.RegistrationId` only |
| 8 | `CampCounter` triple `DbSet` | `CampingRohaniContext.cs:15-17` | Separate types or `CounterType` column |
| 9 | Broken region search | `Pages/Index.cshtml.cs:27-46` | Apply `contactQuery` to the final load |
| 10 | `async void` handlers | `PaymentPage.cshtml.cs:41,77` | `async Task` |
| 11 | Null refs (`Registration.Payment` not included) | `PaymentPage.cshtml.cs:56,66` | `.Include(r => r.Payment)` + null checks |
| 12 | Filtered index with SQL Server syntax | `CampingRohaniContext.cs:159-162` | MySQL-compatible approach |
| 13 | Seeder blocks startup in all environments | `Program.cs:32-46` | Gate to Development; use async startup |
| 14 | Duplicate script tags / orphan root `wwwroot/` | `Shared/_Layout.cshtml`, repo root | Clean up |
| 15 | Custom logging instead of `ILogger` | `Helper/ClsHelper.cs` | Migrate to `ILogger<T>` / Serilog |
| 16 | No tests / empty CI | repo, `.github/workflows/` | xUnit + CI build & test |

## 6. Conventions

- **New pages:** `Pages/<Feature>.cshtml` + `PageModel` in `.cshtml.cs`; shared layout in
  `Pages/Shared/_Layout.cshtml`.
- **Business logic:** move to `Services/` (planned) — keep PageModels thin; inject via DI
  (fix `new ClsCommon(context)` → constructor injection).
- **Names:** PascalCase properties; no magic strings — centralize codes/dates.
- **Data access:** `AsNoTracking()` for read-only; `.Include()` what the view needs.
- **Logging:** prefer `ILogger<T>`; `ClsHelper` is legacy.
- **Git:** `bin/`, `obj/`, `*.user`, local config are ignored — never commit credentials.

## 7. Testing

Add an xUnit project (`CampingRohani.Tests`) covering at minimum:

1. **Pricing engine** (FR-07): matrix of category × section × early-bird → expected totals.
2. **Refund rules** (FR-11): dates relative to D-day → refundable/not per BR-06.
3. **ID generation**: sequential + unique under parallel invocations.
4. **Import dedupe** (FR-05): match / create / conflict cases.

Run: `dotnet test`.

## 8. Definition of ready for a feature

- PRD FR has acceptance criteria (test cases).
- Flowchart for the use case reviewed ([Flowcharts](../Flowcharts/README.md)).
- Security review box ticked ([Security doc](07-Security-Hardening.md)).
- Migration included and applied; manual test steps documented.
