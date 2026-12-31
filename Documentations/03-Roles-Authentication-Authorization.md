# 03 — Roles, Authentication & Authorization

## 1. Current state (Open issues)

- **No authentication anywhere.** `Program.cs` calls `UseAuthorization()` but registers no auth
  services, so no page is protected.
- `/admin/logs` is publicly reachable and lists/reads server log files.
- There is no concept of Master / Admin / Suster / User in the app.

## 2. Target roles (PRD §4)

| Role | Who | Scope |
|---|---|---|
| **Master** | Event director / lead committee | Everything: master data, users, rules, all reports, overrides |
| **Admin** | Committee member | Registrations, payment verification, refunds, transport sections, recaps, open/close registration |
| **Suster** | Sister helping her community | Proxy registration; her own registrants' list and payment status only |
| **Transport PIC** | Per-section transport coordinator | Own section's passenger list, payment status, boarding |
| **User** | Participant / parent | Own registration: pay, upload proof, cancel, view status, WA group link |
| **Public** | Any visitor | Browse camps, prices, contact persons |

Full permission matrix: see [PRD §4](../PRD/PRD-CampingRohani.md#4-personas--roles).

## 3. Proposed implementation

### 3.1 Choice: ASP.NET Core Identity (recommended)

- **Pros:** battle-tested, password hashing, lockout, cookie handling, easy role claims,
  future-proof for more volunteers.
- **Cons:** adds Identity tables and pages; slightly more setup than a hand-rolled cookie login.

**Alternative (lighter):** simple cookie authentication with a single `Users` table and role
string. Acceptable for a community project with < 50 back-office accounts, but more custom code
(lockout, password policy) to maintain. → Recommended default: **ASP.NET Core Identity** with
custom roles `Master`, `Admin`, `Suster`, `TransportPIC`.

### 3.2 Sketch

```
Program.cs
  builder.Services.AddDbContext<AppIdentityDbContext>(...)
  builder.Services.AddIdentity<AppUser, IdentityRole>()
                  .AddEntityFrameworkStores<AppIdentityDbContext>()
                  .AddDefaultTokenProviders();
  app.UseAuthentication();          // before UseAuthorization
  app.UseAuthorization();
```

- `AppUser` extends `IdentityUser` with `FullName`.
- Seed exactly one **Master** account at first run (from configuration, forced password change
  on first login).
- Razor Pages authorization: `[Authorize(Roles = "Master,Admin")]` on admin pages; folder-level
  conventions via `AddRazorPagesOptions().Conventions.AuthorizeFolder("/Admin", "AdminPolicy")`.
- Public registration/payment pages stay anonymous; the participant's **registration code +
  phone** acts as the access key (PRD FR-17). **Current** since 2026-12-31: matching both on
  Cek Pendaftaran, or having just registered, gives that browser 2 hours of access to the
  payment page through an encrypted cookie (`Services/RegistrationAccess.cs`).

### 3.3 Page protection map (planned)

| Area | Allowed roles |
|---|---|
| `/`, `/RegistrationPage` | Anonymous (public) |
| `/#cek` (Cek Pendaftaran) | Anonymous (code + phone) |
| `/PaymentPage` | Anonymous, but only after registering or passing Cek Pendaftaran |
| `/Admin/*` (verification queue, recaps, transport, users, audit) | Master, Admin |
| `/Suster/*` | Suster |
| `/Transport/*` | TransportPIC |
| `/Admin/Logs` | Master, Admin (after fixing path traversal — Security doc §2.2) |

## 4. Requirements to implement (PRD FR-17, NFR-01)

1. Login/logout pages; session timeout (e.g., 30 min idle); password policy (min 10 chars).
2. Master can create/disable accounts and assign roles; audit each change (FR-18).
3. Every role check is **server-side**; hiding a link in the UI is not authorization.
4. Public "check my registration" page: registration code + phone, shows own data only —
   must not allow enumerating other people's registrations (see Security doc §2.7).
5. `/admin/logs` protected and filename-sanitized before it can ship.

## 5. Migration steps (when development starts)

1. Add Identity packages + context; create migration; apply.
2. Add `[Authorize]` conventions per the map above.
3. Seed Master account; hand out Admin/Suster/PIC accounts per region/section.
4. Add the public status page with code+phone verification.
5. Audit every existing page for authorization before Phase 1 release.
