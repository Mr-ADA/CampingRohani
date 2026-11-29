# TODO — Camping Rohani 2027 (prioritized)

> Most critical first. Pick from the top unless a row is **Blocked**.
> Built 2026-11-28, refreshed 2026-11-29 against the code and git state (`development` branch,
> last commit "added admin page, payment DP verification…", **not pushed yet**).
> Finished tasks are moved to **Done** at the bottom. Numbers were re-ordered on 2026-11-29.

**Priority:** 🔴 Critical = must fix before anyone outside the team uses it · 🟠 High = needed for MVP launch ·
🟡 Medium = MVP feature or quality work that can follow · ⚪ Low = Phase 2 / nice to have.
**Effort:** S ≤ half a day · M = 1–3 days · L = a week or more.
**OQ-x** = open question for the committee (PRD §12) — don't hardcode an answer, ask.

## Now: blockers

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 1 | 🔴 Critical | **Apply the `AddAdminIdentity` migration** (`Update-Database`), build, and smoke-test: dev login `/admin/login` → payments queue → verify / reject → Cek Pendaftaran shows the new balance | The migration file exists but the app now seeds Identity tables at startup, so **the app crashes on start** until the DB is updated. The admin area and payment success dialog haven't been through a build test yet | — | S | **New** — waiting on you |
| 2 | 🔴 Critical | **Change the MySQL `root` password** (and ideally create a least-privilege app user), then put the new one in User Secrets | The old password is still readable in git history on GitHub. Moving it to User Secrets is done; the password itself still has to change | — | S | Partial (connection string now in User Secrets, `appsettings*.json` have no password) |
| 3 | 🔴 Critical | Payment page must require **code + phone** (or an unguessable token), not the registration code alone | Codes are sequential (`TPMH20260001`, `…0002`), so a stranger can still open someone else's payment page, see their name and upload a proof. Cek Pendaftaran already checks phone; `PaymentPage` doesn't | — | S–M | Open |
| 4 | 🔴 Critical | Get committee answers to **OQ-1** (DP amount + due date), **OQ-2** (early bird), **OQ-4** (H-14…H-7 refund), **OQ-11** (central vs per-CP bank account), plus the **WhatsApp group invite link** | They block real pricing, refund and fund-recording code. The success dialog has no link to show until you set `WhatsAppGroupUrl` | Committee | Meeting | Waiting |

## Next: MVP must-haves (Phase 1)

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 5 | 🟠 High | Harden registration POST: check `ModelState.IsValid`, reject when `Camp.IsRegistrationOpen` is false, block a second registration for the same person + camp (BR-11), show an error instead of failing silently | Unchanged since 2026-11-28: the POST still skips validation and the open/closed flag | — | M | Open |
| 6 | 🟠 High | Pricing engine in `Services/` (FR-07): DP amount, early bird, full price; replace the **Rp50.000 placeholder** `PaymentPageModel.MinDpAmount` | Users must never set the price; the DP minimum is still a guess | OQ-1, OQ-2 (#4) | M | Partial (Full = remaining balance; DP counted in balance) |
| 7 | 🟠 High | Auto-close registration at deadline (FR-06 / BR-08): `RegistrationDeadline` per camp, server-side check in Asia/Jakarta time, Master/Admin override | Only a manual `IsRegistrationOpen` flag exists, and the registration POST ignores it (#5) | OQ-8 (dates) | M | Open |
| 8 | 🟠 High | Rate limiting on registration, payment, Cek Pendaftaran and `/admin/login` (`AddRateLimiter`), optional CAPTCHA | Spam fills the DB; slows guessing code + phone. Login has account lockout but no IP limit | — | S | Open |
| 9 | 🟠 High | Startup hygiene: run `DatabaseSeeder` only in Development, drop the blocking `.Wait()`, decide how migrations run on deploy; make sure the server never runs as `Development` (it would create the test admin with the password in `IdentitySeeder.cs`) | A seeding error still kills startup (see #1), and the dev test login must never exist in production | — | S | Open |
| 10 | 🟠 High | Hosting + deployment: pick host, production MySQL, HTTPS, backups + tested restore, set `SeedSuperAdmin` + `WhatsAppGroupUrl` as env vars (`Documentations/08`) | Needed before the public link goes out | #2 | M | Open |
| 11 | 🟠 High | Push `development` to GitHub once #1 passes, then open a PR into `master` | Today's admin work exists only on your laptop | #1 | S | Open — ask Claude when ready |

## Then: remaining MVP features + quality

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 12 | 🟡 Medium | Transport sections in registration + Transportation payment (FR-12, BR-02 cost + markup) | Model exists (`TransportSection`) but no UI or payment flow | OQ-3 (markup) | L | Open (model only) |
| 13 | 🟡 Medium | Suster pages: proxy registration, see own registrants only (FR-03, BR-12) | Role and login exist; no Suster screens yet | — | M | Partial (role exists) |
| 14 | 🟡 Medium | Transport PIC pages: passenger list for own section, boarding check | Role exists; no screens yet | #12 | M | Partial (role exists) |
| 15 | 🟡 Medium | SD chaperone (pendamping) registration (FR-04, BR-09) | SD camp requires a chaperone | OQ-7 | M | Open |
| 16 | 🟡 Medium | Cancellation & refund rules engine (FR-11, BR-06/07) | Transport ≥H-14 refundable, ≤H-7 not; middle window and camp fee unknown | OQ-4, OQ-5 | M | Open |
| 17 | 🟡 Medium | Full participant lists + recaps for Suster / Transport PIC / funds (FR-13, FR-14) | Committee needs counts and money totals per role | #13, #14 | M | Partial (admin dashboard: registrations, lunas, menunggu, dana terverifikasi per camp) |
| 18 | 🟡 Medium | Fund recording per central account once OQ-11 is answered | Verified funds are tracked per contact person for now | OQ-11 | S–M | Partial |
| 19 | 🟡 Medium | Move registration logic into `Services/`, add xUnit tests (pricing, refund, IDs, payment review) + CI build | Rules with money attached should be tested | — | M | Partial (`CounterService`, `PaymentReviewService` done; no tests) |
| 20 | 🟡 Medium | Replace `ClsHelper` file logging with `ILogger` (Serilog), redact phone/email from logs | Custom logger is slow and logs personal data | — | M | Partial |
| 21 | 🟡 Medium | WA group link per camp or region (BR-13) | One global link works for now | OQ-9 | S | Partial (global link in success dialog) |
| 22 | 🟡 Medium | Delete orphan root `appsettings.json` and root `wwwroot/` from disk | Already git-ignored, but they confuse which settings are live | — | S | Partial (ignored in `.gitignore`) |

## Later: Phase 2

| # | Priority | Task | Why | Blocked by | Effort | Status |
|---|---|---|---|---|---|---|
| 23 | ⚪ Low | Google Form import + Apps Script (idempotent, token-protected) and form auto-close (FR-05, FR-20) | Hybrid plan: GForm stays as an intake channel | OQ-10 | L | Open |
| 24 | ⚪ Low | Extend audit trail to refunds, open/close, imports, user changes (FR-18) | Accountability for money actions | #16, #23 | M | Partial (payment verify/reject + staff logins logged) |
| 25 | ⚪ Low | WA reminders: unpaid DP, H-7 preparation (FR-16) | Fewer manual follow-ups | #21 | M | Open |
| 26 | ⚪ Low | Excel export + exports for participants and recaps (FR-19) | Committee works in spreadsheets | #17 | S–M | Partial (payments CSV on `/admin/payments`) |
| 27 | ⚪ Low | Store enums as strings, other `notes-me.md` §4 cleanups | Readability of raw DB data | — | S | Open |

## Done

**2026-11-29** (committed on `development`, not pushed; build test pending in #1)
- Identity + roles (SuperAdmin, Master, Admin, Suster, TransportPIC), `/admin/login` with lockout, venue scope, dev test login
- `/admin/logs` locked to Admin policy
- Path traversal in `ClsHelper.ReadLogFile` fixed (only `Log_yyyy-MM-dd.txt` accepted)
- UC-05 verification queue `/admin/payments`: proof viewer, verify / reject with reason, CSV export; `AsNoTracking` cycle bug in payment detail fixed
- Cek Pendaftaran counts pending + verified DP and shows the remaining amount
- Payment success dialog with WhatsApp group button, redirect to home after payment
- Connection string moved to User Secrets; `appsettings.Development.json` git-ignored

**Before 2026-11-29**
- Data model refactor, single clean `InitialCreate` (2026-11-19)
- Atomic ID generation via `CounterService` (2026-11-20)
- UC-04 payment + proof upload, content-checked, stored outside `wwwroot` (2026-11-20, hardened 2026-11-28)
- Cek Pendaftaran lookup by code + phone (2026-11-22)
- Home, registration and payment pages redesigned (2026-11-23 / 25)

## Suggested order

**#1** (today, it unblocks running the app) → **#2** and **#3** (both small) → **#11** push →
**#5** → **#8** → **#9** · chase **#4** with the committee in parallel.
