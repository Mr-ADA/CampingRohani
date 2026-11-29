# PROJECT MEMORY — CampingRohani

> Auto-maintained digest of everything known about this project. Read this first in any new
> session. Source of truth documents:
> - `PRD/PRD-CampingRohani.md` (requirements, v0.1 draft 2026-11-15)
> - `Documentations/00-README.md` … `08-Deployment-Guide.md`
> - `Flowcharts/UC-01` … `UC-12` (Mermaid use-case flows)
> - `notes-me.md` (earlier codebase analysis)
>
> **Prioritized to-do list: [`TODO.md`](TODO.md)** (solution root) — most critical first; update its Status column as work lands.

---

## 1. What this project is

**Camping Rohani** — registration, payment & transportation admin system for a nationwide
Catholic camping event with 3 categories: **SD (elementary)**, **SMP (junior high)**, **Mahasiswa
(university)**. Replaces manual Google-Form + contact-person (CP) money collection with a web
system where **all funds are recorded and verified**.

**Stack (current code):** C# / .NET 8, ASP.NET Core **Razor Pages**, EF Core 8 + Pomelo MySQL,
Bootstrap 5 + jQuery + Feather Icons, custom CSS in `wwwroot/css/site.css`. **No auth, no service
layer, no tests, no API** yet.

**Layout:** repo root = `CampingRohani.sln` + docs folders (`PRD/`, `Documentations/`,
`Flowcharts/`, `notes-me.md`, this file). Web project = `CampingRohani/` (`Pages/` views+code-behind,
`Model/`, `Data/`, `Helper/`, `Middleware/`, `Migrations/`, `wwwroot/`, `Program.cs`).

---

## 2. Target vision (PRD)

### Roles & permissions (PRD §4)
| Role | Scope |
|---|---|
| **Master** | Everything (master data, users, rules, overrides) |
| **Admin** | Registrations, payment verify/reject, refunds, transport sections, recaps, open/close registration |
| **Suster** | Proxy-register participants for her community; sees **own registrants only** |
| **Transport PIC** | Own section only: passenger list, payment status, mark boarding |
| **User** | Own registration: pay, upload proof, cancel, view status, WA group link |
| **Public** | Browse camps/prices/CPs |

### Business rules (PRD §5, BR-xx)
- **BR-01** Base prices: SD **Rp350.000**, SMP **Rp250.000**, Mahasiswa **Rp350.000** (SMA = OQ-6).
- **BR-02** Transport fee = cost + **markup**, configured **per section** (markup % = OQ-3).
- **BR-03/05** Payment types: DP, Early Bird (new), Full, Transportation. DP amount & early-bird % = OQ-1/OQ-2.
- **BR-06** Transport refund: cancel ≥ **H-14** → refundable; ≤ **H-7** → **not** refundable; H-14…H-7 window = OQ-4. Camp fee/DP refund policy = OQ-5 (BR-07).
- **BR-08** Registration **closes automatically** at deadline (web server-side + Apps Script closes GForm); manual override only by Master/Admin, audited.
- **BR-09** SD camp requires **chaperone (pendamping)** (fee/ratio = OQ-7).
- **BR-10** Each payment has **one proof**, admin-reviewed. Status flow `Pending → Verified → Success` **+ new `Rejected`** (resubmit allowed).
- **BR-11** One participant = one registration per camp; GForm import dedupes by name+phone+email, conflicts flagged.
- **BR-12** Suster registrations tagged with Suster as **registrar**.
- **BR-13** **WA group invite link** per camp/region shown on confirmation + dashboard reminder badge.

### Functional requirements (PRD §7)
- **Registration:** FR-01 browse camps · FR-02 self-register (one transaction) · FR-03 via Suster · FR-04 chaperone · FR-05 GForm import (idempotent, dedupe) · FR-06 auto-close.
- **Payment:** FR-07 pricing engine (server-side, users never type price) · FR-08 DP/EarlyBird/Full/Transport · FR-09 proof upload (JPG/PNG ≤5MB, compressed, random filename, outside wwwroot) · FR-10 verification queue + fund recording · FR-11 cancellation & refund rules engine.
- **Transport:** FR-12 sections with PIC/capacity/price/passenger list, boarding on D-day.
- **Lists/recaps:** FR-13 filterable/exportable participant lists · FR-14 live recaps (master, Suster, transport per section, funds) < 5 s.
- **Admin:** FR-15 role-based UI (server-side) · FR-16 WA link+reminder · FR-17 Identity accounts (public users: code+phone, no account) · FR-18 audit trail · FR-19 CSV/Excel export · FR-20 Apps Script auto-close + transport payment helper.

### NFRs (§8): security first (fix known vulns), server-side upload validation, rate limiting, no
secrets in repo, Indonesian mobile-first UI, public pages <3 s, atomic registration, backups,
service layer + tests for pricing/refund rules, auditability.

### Architecture decision (§9, M-16): **hybrid** — ASP.NET Core app = **source of truth**;
existing **Google Form stays** as intake channel; **Apps Script** imports rows (idempotent, cursor-based,
token-authenticated), closes the form at deadline, may assist transport payments. Option A recommended.

### Phases (§11)
- **Phase 0 (blocker):** auth + roles, protect `/admin/logs`, fix path traversal, remove plaintext credentials.
- **Phase 1 (MVP):** FR-01…04, 06…15, 17 (event-critical flows).
- **Phase 2:** FR-05, 16, 18, 19, 20 (GForm import, WA reminders, audit, exports, Apps Script).

### Open questions (OQ-1…12): DP amount/due date; early-bird %/window; transport markup; H-14…H-7
refund window; camp fee/DP refund policy; SMA price; chaperone fee/ratio; deadline dates; WA link
granularity; GForm sync frequency; one central bank account vs per-CP; public users code+phone (assumed).

---

## 3. Current codebase facts (verified)

### Entities (`Model/`)
Camp · Region · ContactPerson · Participant · Registration · RegistrationContactPerson (junction) ·
Payment · TransportSection · counters (`RegistrationCounter`, `PaymentCounter`, `ParticipantCounter`).
Enums: `PaymentType {DP, Full, Transportation, CancelFull, CancelDP, CancelTransportation, NotPaid}`
(+ planned `EarlyBird`), `PaymentStatus {Pending, Verified, Success}` (+ planned `Rejected`).

> **2026-11-20 counters:** atomic ID generation via `Services/CounterService` — transaction +
> `SELECT … FOR UPDATE` row lock; scopes: registration per camp, payment per camp+day,
> participant per year. `RegistrationPage` commits counters + inserts in one transaction.
> `CampCounter` removed.
>
> **2026-11-20 payment (UC-04):** `PaymentPage` POST implemented — Full (fixed camp price) + DP
> (user-entered) types; proof upload (JPG/PNG ≤5 MB → `App_Data/Proofs`, GUID filename); the
> `NotPaid` placeholder is updated in place on first submit, status → `Pending`.
> `PaymentStatus.Rejected` + `Payment.Notes`/`RejectionReason` added. UC-05 (admin verify)
> deferred until authentication exists.

> **2026-11-19 refactor:** `Registration 1:N Payment` (was 1:1), `Participant 1:N Registration`
> + unique `(ParticipantId, CampId)`, added `TransportSection` (per-camp, plain-text PIC), removed
> `Registration.PaymentId`, `Payment.CampId`, `Camp.ContactPersons` (shadow FK), fixed
> `Participant→Region` (Cascade→NoAction) and the invalid filtered index. Migrations reset to a
> single clean `InitialCreate`. See `Documentations/02-Data-Model.md`.

### ID formats (kept for compatibility)
- Registration: `{CampCode}{running:D4}` e.g. `TPMH20260001` (`ClsCommon.GenerateRegistrationCode`)
- Participant: `P{year}{running:D4}` e.g. `P20260001`
- Payment: `{CampId:D2}{ddMMyyyy}{running:D4}`

### Known code issues (must fix; see `Documentations/05` §5, `07`, `notes-me.md`)
1. `/admin/logs` unprotected 🔴 · 2. path traversal in `ClsHelper.ReadLogFile` 🔴 ·
3. plaintext DB password in `appsettings.Development.json` 🔴 · 4. no auth anywhere 🔴 ·
5. no rate limiting 🟠 · 6. proof upload = client-side only, POST empty 🟠 · 7. sequential IDs +
log disclosure 🟠 · 8. ID race conditions (`max+1`) 🟡
9. Business logic inline in PageModels (no `Services/`) · 10. `ClsCommon` `new`ed not DI ·
11. `CampCounter` = 3 `DbSet`s on one table · 12. double-sided `Registration↔Payment` FK (EF
warning) · 13. model/migrations/live DB **drift** (stale `camps.RegionId`, snapshot has
`ContactPerson.CampId`) — seeder fails · 14. seeder `.Wait()` blocks startup, runs in all
environments · 15. broken region search (`contactQuery` unused) · 16. `async void` handlers ·
17. `PaymentPage` null-refs (`Payment` not `.Include`d) · 18. filtered index uses SQL Server
syntax `HasFilter("[IsPrimary] = 1")` (invalid for MySQL) · 19. enums stored as int ·
20. custom logging instead of `ILogger` · 21. no tests / empty CI.

### Current page flow
`Index` (camps + broken search) → `RegistrationPage` (POST does everything inline, 3×
SaveChanges, not atomic) → `PaymentPage` (GET only; **POST empty**) → `Admin/Logs` (unsafe).

### Use-case flowcharts (`Flowcharts/UC-xx`)
UC-01 self-registration · UC-02 via Suster · UC-03 chaperone · UC-04 payment+proof ·
UC-05 verify & fund record · UC-06 cancel/refund (H-14/H-7) · UC-07 auto-close · UC-08 transport
sections · UC-09 recaps · UC-10 WA group link/reminder · UC-11 master data & users ·
UC-12 GForm/Sheets/Apps Script. (Actors, triggers, pre/post-conditions in each file.)

---

## 4. Recent UI work (header) — current state

Floating header implemented in `Pages/Shared/_Layout.cshtml` + `wwwroot/css/site.css` + `wwwroot/js/site.js`:

- `header.site-header` = `position: fixed`, `--header-height: 96px` (mobile 72px),
  `background-color: transparent` (⚠ user-changed from white — see below), soft shadow.
- Layout: brand left (`<span class="brand-accent">Camping</span> Rohani`), center **peach pill**
  `#f3c7a2` with links Home→`#home`, Registrasi→`#registration`, Kontak→`#contact`; right side
  intentionally **blank** (no CTA). Mobile: hamburger dropdown.
- Brand colors: CAMPING = `var(--primary)` `#f2b401` (gold), ROHANI = `var(--secondary)` `#3e1407`
  (dark brown). **Hover effect disabled** (locked colors), **underlines removed** for all header links.
- `body { padding-top: var(--header-height) }` + `scroll-padding-top` keep the hero banner clear.
- ⚠ **Known contrast issue:** with `background-color: transparent`, ROHANI (#3e1407) sits on the
  dark page background (#3e1407) and is nearly invisible. Options discussed: restore
  `background-color: var(--header-bg)` (rgba(255,255,255,0.96)) or lighten ROHANI.
- Leftover header vars in `:root`: `--header-bg`, `--header-text`, `--header-accent` (some unused).
- Removed: old `.navbar` styles, duplicate `site.js` script tag, broken `data-feather="registration"`.

---

## 5. Status & next steps (updated 2026-11-20)

**Done:** data model refactor (1:N payment, 1:N participant↔registration, `TransportSection`,
dead columns removed) · atomic `CounterService` (issues #8/#9) · payment POST UC-04 (Full/DP,
proof upload → `App_Data/Proofs`, `Rejected` status) · migrations reset to one `InitialCreate` ·
**"Cek Pendaftaran" section on home page (2026-11-22)** — phone + registration code lookup (GET),
result card (name, code, camp, status, type, Total Dibayar, Sisa Pembayaran + "Lanjutkan
Pembayaran" button), "Kamu belum mendaftar…" when not found ·
**home page redesigned (2026-11-23)** to the cream/gold layout from the reference picture:
hero (badge, BE COURAGEOUS!, quote, poster card), 3-step strip, data-driven camp cards
(open camp = dark highlighted card), "Bersama, kita bertumbuh", "Sudah mendaftar?" check card,
contact grid + region search. Header/footer restyled (cream header, dark CTA pill, dark footer).
Global `body` now cream + dark brown text; home page uses `body.home-page`; registration/payment
keep their dark sections + white cards. Contact region filter fixed.

**2026-11-25 — registration page redesigned** to the reference (step 2 of 3): stepper
(Pilih camping ✓ → Data peserta → Pembayaran), heading "Langkah baru dimulai dari sini.",
two-column layout — white form card (Data pribadi + Pilihan camping + terms) and dark
"CAMPING PILIHANMU" summary card (date/location/price), pale "Setelah mengisi formulir" steps,
Kembali + Lanjut ke pembayaran actions. Confirmation modal kept. Thin text footer only on this
page (`ViewData["ThinFooter"]`); other pages keep the dark footer. `RegistrationPage` now always
resolves `SelectedCamp` (defaults to first camp) so the summary renders.

**2026-11-25 — payment page redesigned** to the reference (step 3 of 3): stepper
(Pilih camping ✓ → Data peserta ✓ → Pembayaran), "Selesaikan pembayaranmu." heading, dark summary
bar (participant / camp / total), two columns — contact-person selection + bank-transfer card
(Salin/copy) + help (left) and payment confirmation form (right: Full/DP type cards, formatted Rp
amount, selected CP, proof upload **JPG/PNG/PDF ≤5 MB**, notes), thin footer. `CurrentPayment` now
ignores the `NotPaid` placeholder, so a fresh registration shows "Menunggu pembayaran". Server
proof validation now also accepts `.pdf`.

**2026-11-28 — payment upload hardened** (`PaymentPage.cshtml(.cs/.css)`): proof checked by
content (JPG/PNG/PDF magic bytes) and saved with the detected extension · Post/Redirect/Get after
submit (refresh can't duplicate) · DP min **Rp50.000 placeholder** (`PaymentPageModel.MinDpAmount`,
pending OQ-1) and must be below the remaining balance · "Full" = remaining balance (non-rejected
DP/Full payments count as paid) · form hidden while a payment is Pending or when fully paid ·
Rejected payment shows the reason and is **replaced in place** on resubmit (old proof deleted) ·
saved proof deleted if the DB save fails · request size capped at 6 MB. Tested against MariaDB.
Still open: payment page is reachable by registration code alone (sequential → enumerable);
should also require phone (Security doc #7).

**2026-11-28 — `TODO.md` added** at the solution root: 27 tasks ranked Critical → Low with blockers (OQs), effort and status. Treat it as the live backlog; the list below is the older summary.

**2026-11-29 — Payment success dialog (BR-13, TODO #21):** after a DP or full payment is submitted
(PRG redirect), `PaymentPage` shows a modal: "Terima kasih sudah mendaftar" / "Pembayaran anda sedang
diverifikasi" / "Harap bergabung di group whatsapp di bawah ini", WhatsApp logo (inline SVG), a
"Gabung grup WhatsApp" button and "Oke, kembali ke beranda" → `/Index`. Link comes from
`appsettings.json` → `WhatsAppGroupUrl` (only https `chat.whatsapp.com` / `wa.me` accepted; empty =
"Link grup akan segera dibagikan oleh panitia."). One global link for now; per camp/region = OQ-9.
The dialog also shows the **ID Pendaftaran** (`RegistrationId`, the code "Cek Pendaftaran" asks for) large, with a
"Salin ID" copy button and the caption "Harap simpan / screenshot ID ini sebagai referensi".

**2026-11-29 — Admin area at `/admin` (TODO #5, #3, #8, #2):** ASP.NET Core Identity in the same
`CampingRohaniContext` (now `IdentityDbContext<AppUser>`). One login (`/admin/login`, lockout 5 tries / 15 min,
30 min idle timeout, min 10-char password with a digit) + role-based dashboard. Roles seeded: SuperAdmin (IT team,
all venues), Master, Admin, Suster, TransportPIC (Suster/PIC pages later). No public sign-up: accounts come from
`IdentitySeeder` (first SuperAdmin from config `SeedSuperAdmin:Email/Password`; test Admin in Development only).
New `Venue` table (`tumpang` default, future subdomains); `Camp.VenueId` and `AppUser.VenueId` (null = all venues)
scope what an admin sees. Payment verification `/admin/payments` (+ `/admin/payments/{id}`): Pending queue oldest
first, proof streamed from `App_Data/Proofs` to admins only, Verify (status `Verified`) / Reject (reason shown to
the participant, who can resubmit). Conditional update so two admins can't both act. `Payment.ReviewedBy*` +
append-only `AdminAuditLogs` (verify/reject/login). Dashboard counts + CSV export. `/admin/logs` locked to admins,
`ClsHelper.ReadLogFile` path traversal fixed. Needs migration `AddAdminIdentity` (not yet created/applied).

**Next:**
1. **Phase 0 security:** Identity + roles (Master/Admin/Suster/TransportPIC), protect `/admin/logs`,
   fix path traversal, move credentials to User Secrets/env.
2. **UC-05 (admin verify queue)** — now that UC-04 is done; needs Phase 0 auth first.
3. **Service layer expansion:** pricing/refund/import logic → `Services/`.
4. **Add tests (xUnit):** pricing, refund rules, ID generation, import dedupe. Add CI.
5. **Phase 1 features:** transport-section selection in registration, recaps, role UIs, auto-close,
   public status page (code + phone).
6. **Phase 2:** GForm import + Apps Script, WA reminders, audit, exports.

**Open reminders:**
- **Auto-migration** — user deferred `db.Database.Migrate()` on startup ("case-based, gauge later"). Remind later.
- 2026-11-20: `Table 'campingrohani.registrationcounters' doesn't exist` — the counter migration was
  not applied. User will drop+recreate the dev DB themselves. DB name = `CampingRohani` (dev password
  in `appsettings.Development.json`). Stray `ConnectionStrings1` typo in `appsettings.json` to clean up.

## 6. Conventions (from `Documentations/05` §6)

- New pages: `Pages/<Feature>.cshtml` + PageModel; thin PageModels, logic in `Services/`.
- PascalCase properties; no magic strings; `AsNoTracking()` for reads; `.Include()` what the view needs.
- Logging: prefer `ILogger<T>` (Serilog); `ClsHelper` is legacy. Never commit credentials.
- Status markers in docs: **Current** / **Planned** / **Open issue**. Refs: `FR-xx`, `BR-xx`, `OQ-xx`, `M-1…16`.
- Timezone for all deadline math: **Asia/Jakarta**.
