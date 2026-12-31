# 07 — Security Hardening

All findings verified against the code on 2026-11-15. Status: **Open** = not yet fixed ·
**Planned** = fix designed in PRD/docs · **OK** = safe as-is.

## 1. Vulnerabilities to fix before going live

| # | Sev | Finding | Location | Fix | Status |
|---|---|---|---|---|---|
| 1 | 🔴 Critical | **Unprotected admin log page** — `/admin/logs` has no authentication; anyone can read server logs (stack traces, paths, internals) | `Pages/Admin/Logs.cshtml.cs`, `Program.cs` | Add authentication + `[Authorize(Roles="Master,Admin")]` ([doc 03](03-Roles-Authentication-Authorization.md)) | Open |
| 2 | 🔴 Critical | **Path traversal** — `?selectedLog=..\..\appsettings.json` can read any file the process can access | `Helper/ClsHelper.cs` `ReadLogFile` (raw `Path.Combine`) | `Path.GetFileName()` validation, reject separators/`..`, confine to the log directory | Open |
| 3 | 🔴 High | **Plaintext DB credentials** in `appsettings.Development.json` (and password-less `root` in production config) | `appsettings*.json` | User Secrets (dev), environment variables/secret manager (prod), least-privilege DB account | Open |
| 4 | 🔴 High | **No authentication/authorization anywhere** — no identity system; future admin screens would inherit the gap | whole app | ASP.NET Core Identity + roles (Master/Admin/Suster/TransportPIC) | Planned (FR-17) |
| 5 | 🟠 Medium | **Rate limiting / anti-abuse** on public forms | `Middleware/PublicFormRateLimit.cs` | POSTs limited per IP per minute: Cek Pendaftaran 10, staff login 10, registration 20, payment 20. Optional CAPTCHA not added | **Fixed** 2026-12-31; needs forwarded headers behind a proxy ([doc 08](08-Deployment-Guide.md)) |
| 6 | 🟠 Medium | **File upload without server-side validation** — proof upload is client-side-only today (5 MB, `image/*`); the moment the POST is implemented it becomes a real upload risk | `PaymentPage.cshtml(.cs)` | Server-side: content-type + extension allow-list, size limit, random filenames, store outside `wwwroot`, safe `Content-Type` when serving (FR-09) | Planned |
| 7 | 🟠 Medium | **Predictable registration codes + information in logs** — codes are sequential, so anyone can guess another one | `Services/RegistrationAccess.cs`, `PaymentPage.cshtml.cs`, `ClsHelper.cs` | Payment page now needs code **+ phone** (§2.1). Still to do: redact sensitive data from logs | **Partly fixed** 2026-12-31 (access done, logs open) |
| 8 | 🟡 Low | **Counter race conditions** — `max+1` ID generation without transaction/unique index can produce duplicate IDs under concurrent registrations | `ClsCommon.cs`, `RegistrationPage.cshtml.cs` | Transactional counters + unique indexes | Open |

## 2. Things that are already OK

- **SQL injection:** re-checked 2026-12-31. All queries go through EF Core; the only raw SQL
  (`CounterService`) passes values as parameters. Search uses `EF.Functions.Like` with a parameterized value — safe.
- **XSS in views:** Razor HTML-encodes `@Model.*` by default — safe unless `@Html.Raw()` is
  introduced on user input (never do that).
- **Anti-forgery:** Razor Pages auto-validates antiforgery tokens on POST; keep the Form Tag
  Helper if you later switch to `fetch`/AJAX.

### 2.1 Payment page access (added 2026-12-31)

Registration codes are identifiers, not secrets. Participants may share them freely.

1. Registering, or matching code + phone on Cek Pendaftaran, grants the browser access to that registration.
2. The grant is an encrypted, HttpOnly cookie, valid for 2 hours and holding at most 5 registrations.
3. `PaymentPage` checks it on GET **and** POST. Otherwise it redirects to `/#cek`, with the same
   answer for real and made-up codes.
4. Cek Pendaftaran submits by POST, so phone numbers stay out of URLs, browser history and access logs.

**Known limit:** someone who knows both the code and the phone number gets in. An OTP would be
needed to prevent that. Any new page showing one registration must also call `IRegistrationAccess.IsGranted`.

## 3. Planned security requirements (PRD NFR-01…NFR-04)

1. Role-based access on every admin/sensitive page (server-side).
2. Proof upload: validated, renamed, stored outside `wwwroot`.
3. Rate limiting on public forms.
4. Secrets never in the repository (DB password, Apps Script API token).
5. Import endpoint (Apps Script → app) protected by a per-environment token; rotated pre/post event.
6. Sensitive actions audited (verification, refunds, open/close, imports, user changes).
7. HTTPS enforced (already: `UseHttpsRedirection` + HSTS in production).

## 4. Pre-launch security checklist

- [ ] Items 1–4 fixed and merged; admin logs protected + traversal-proof.
- [ ] Identity deployed; Master account password changed from the seed default.
- [ ] Proof-upload POST implemented with server-side validation (item 6).
- [x] Rate limiting enabled on public forms.
- [ ] DB credentials moved out of config files; repo scanned for secrets.
- [x] Public status and payment pages verified: cannot open registrations without code+phone.
- [ ] Apps Script token set per environment; script permissions minimal.
- [ ] Backup + restore procedure tested (see [Deployment Guide](08-Deployment-Guide.md)).
