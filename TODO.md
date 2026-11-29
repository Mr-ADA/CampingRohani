# TODO — Camping Rohani 2027 (prioritized)

> Most critical first. Pick from the top unless a row is **Blocked**.
> Built 2026-11-28 from `PRD/`, `Documentations/`, `Flowcharts/`, `notes-me.md`, `PROJECT-MEMORY.md`
> and a check of the current code. Update the **Status** column as you go.

**Priority:** 🔴 Critical = must fix before anyone outside the team uses it · 🟠 High = needed for MVP launch ·
🟡 Medium = MVP feature or quality work that can follow · ⚪ Low = Phase 2 / nice to have.
**Effort:** S ≤ half a day · M = 1–3 days · L = a week or more.
**OQ-x** = open question for the committee (PRD §12) — don't hardcode an answer, ask.

## Now: security blockers (Phase 0)

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 1 | 🔴 Critical | Rotate the MySQL `root` password, create a least-privilege app DB user, move the connection string to **User Secrets** (dev) / env vars (prod) | The real password was public in earlier commits and is **still in `CampingRohani/appsettings.Development.json`** today | — | S | Open |
| 2 | 🔴 Critical | Fix path traversal in `ClsHelper.ReadLogFile` (`Path.GetFileName`, reject `..`/separators, confine to log dir) | `/admin/logs?selectedLog=..\..\appsettings.Development.json` can read any file, including the DB password | — | S | Done locally 2026-11-29 (only `Log_yyyy-MM-dd.txt` names accepted) |
| 3 | 🔴 Critical | Lock `/admin/logs` (interim: only in Development; final: `[Authorize(Roles="Master,Admin")]` after #5) | Anyone can read server logs (stack traces, names, phones) | #5 for final fix | S | Done locally 2026-11-29 (`/admin/logs` = Admin policy: SuperAdmin, Master, Admin) |
| 4 | 🔴 Critical | Payment page must require **code + phone** (or an unguessable token) — not the registration code alone | Codes are sequential (`TPMH20260001`, `…0002`), so a stranger can open others' payment pages, see names and upload proofs | — | S–M | Open |
| 5 | 🔴 Critical | ASP.NET Core **Identity + roles** (Master, Admin, Suster, TransportPIC), seed a Master account, login page | Every admin screen (verification, recaps, master data) depends on it. Must come **before** #8 | — | M–L | Done locally 2026-11-29, needs build + `Add-Migration AddAdminIdentity`. Roles SuperAdmin/Master/Admin/Suster/TransportPIC, login `/admin/login`, lockout, venue scope; Suster/PIC pages later |
| 6 | 🔴 Critical | Get committee answers to **OQ-1** (DP amount + due date), **OQ-2** (early-bird % + window), **OQ-4** (H-14…H-7 refund), **OQ-11** (central vs per-CP bank account) | These block real pricing, payment and refund code. Not coding work, but it's the critical path | Committee | Meeting | Waiting |

## Next: MVP must-haves (Phase 1)

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 7 | 🟠 High | Harden registration POST: check `ModelState.IsValid`, reject when `Camp.IsRegistrationOpen` is false, block a second registration for the same person + camp (BR-11), show an error instead of failing silently | Today the POST skips validation and the open/closed flag, and on an exception just re-renders the form with no message | — | M | Open |
| 8 | 🟠 High | **UC-05 admin verification queue**: list Pending payments, view proof (served safely from `App_Data/Proofs`), Verify / Reject with reason, record funds (FR-10) | Payments currently stay `Pending` forever; the whole "all funds recorded" goal depends on this | #5, OQ-11 | L | Done locally 2026-11-29, needs build + `Add-Migration AddAdminIdentity`. Queue `/admin/payments`, proof viewer, verify/reject with reason; funds per CP until OQ-11 |
| 9 | 🟠 High | Pricing engine in `Services/` (FR-07): DP amount, early bird, full price; replace the **Rp50.000 placeholder** `PaymentPageModel.MinDpAmount` | Users must never set the price; current DP minimum is a guess | OQ-1, OQ-2 (#6) | M | Partial (Full = remaining balance done) |
| 10 | 🟠 High | Auto-close registration at deadline (FR-06 / BR-08): `RegistrationDeadline` per camp, server-side check in Asia/Jakarta time, Master/Admin override | Only a manual `IsRegistrationOpen` flag exists, and the registration POST doesn't check it (#7) | OQ-8 (dates) | M | Open |
| 11 | 🟠 High | Rate limiting on registration, payment and "Cek Pendaftaran" (`AddRateLimiter`), optional CAPTCHA | Spam fills the DB and burns ID numbers; also slows brute-forcing code + phone | — | S | Open |
| 12 | 🟠 High | Startup hygiene: run the seeder only in Development, drop the blocking `.Wait()`, decide on migrations at deploy (auto-`Migrate()` was deferred) | Seeder runs in every environment and a seeding error kills startup | — | S | Open |
| 13 | 🟠 High | Hosting + deployment: pick host, production MySQL, HTTPS, backups + tested restore (`Documentations/08`) | Needed before the public link goes out | #1 | M | Open |

## Then: remaining MVP features + quality

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 14 | 🟡 Medium | Transport sections in registration + Transportation payment (FR-12, BR-02 cost + markup) | Model exists (`TransportSection`) but no UI or payment flow | OQ-3 (markup) | L | Open (model only) |
| 15 | 🟡 Medium | Suster proxy registration, sees own registrants only (FR-03, BR-12) | Many participants register through Susters | #5 | M | Open |
| 16 | 🟡 Medium | SD chaperone (pendamping) registration (FR-04, BR-09) | SD camp requires a chaperone | OQ-7 | M | Open |
| 17 | 🟡 Medium | Cancellation & refund rules engine (FR-11, BR-06/07) | Transport ≥H-14 refundable, ≤H-7 not; middle window and camp fee unknown | OQ-4, OQ-5 | M | Open |
| 18 | 🟡 Medium | Participant lists + live recaps for Admin / Suster / Transport PIC / funds (FR-13, FR-14) | Committee needs counts and money totals | #5, #8 | M | Partial (admin dashboard: registrations, lunas, menunggu, dana terverifikasi per camp) |
| 19 | 🟡 Medium | Move registration/payment logic into `Services/`, add xUnit tests (pricing, refund, IDs) + CI build | Rules with money attached should be tested; PageModels are fat | — (do alongside #9, #17) | M | Partial (`CounterService` done) |
| 20 | 🟡 Medium | Replace `ClsHelper` file logging with `ILogger` (Serilog), redact phone/email from logs | Custom logger is slow and logs personal data (security doc #7) | — | M | Partial (`PaymentPage` uses `ILogger`) |
| 21 | 🟡 Medium | Show WA group link on confirmation / status (BR-13) | Easy win for participants | OQ-9 (per camp or region) | S | Partial (success dialog after payment reads one global `WhatsAppGroupUrl` from `appsettings.json`; per camp/region waits on OQ-9) |
| 22 | 🟡 Medium | Repo cleanup: delete orphan root `appsettings.json` (`Database=app_data`) and root `wwwroot/`, confirm `.gitignore` excludes `bin/`, `obj/`, `Logs/`, `App_Data/Proofs/`, `*.log` | Proof images are personal data; stray config confuses which settings are live | — | S | Open |

## Later: Phase 2

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 23 | ⚪ Low | Google Form import + Apps Script (idempotent, token-protected) and form auto-close (FR-05, FR-20) | Hybrid plan: GForm stays as an intake channel | OQ-10, #5 | L | Open |
| 24 | ⚪ Low | Audit trail for verify/reject/refund/open-close/imports (FR-18) | Accountability for money actions | #5, #8 | M | Partial (`AdminAuditLogs`: payment verify/reject + staff logins) |
| 25 | ⚪ Low | WA reminders: unpaid DP, H-7 preparation (FR-16) | Fewer manual follow-ups | #21 | M | Open |
| 26 | ⚪ Low | CSV / Excel export of lists and recaps (FR-19) | Committee works in spreadsheets | #18 | S–M | Partial (payments CSV export on `/admin/payments`) |
| 27 | ⚪ Low | Store enums as strings, other `notes-me.md` §4 cleanups | Readability of raw DB data | — | S | Open |

## Already done (for reference)

- Data model refactor: Registration 1:N Payment, Participant 1:N Registration, `TransportSection`, single clean `InitialCreate` (2026-11-19)
- Atomic ID generation via `CounterService` (2026-11-20)
- UC-04 payment + proof upload: content-checked JPG/PNG/PDF ≤ 5 MB outside `wwwroot`, PRG, reject → resubmit (2026-11-20, hardened 2026-11-28)
- "Cek Pendaftaran" lookup by code + phone (2026-11-22)
- Home, registration and payment pages redesigned (2026-11-23 / 25)

## Suggested order

**#1 → #2 → #3 → #4** (one short session, all S) · chase **#6** with the committee in parallel ·
**#5 Identity** → **#7** → **#8 verification queue** → **#9–#13** → launch → Medium list.
