# 08 — Deployment Guide

## 1. Environments

| Environment | Purpose | Hosting suggestion |
|---|---|---|
| Development | local machine | `dotnet run` (launchSettings) |
| Staging | committee testing before the event | same as production, smaller VM |
| Production | live event | any Windows/Linux host with .NET 8 + MySQL 8 |

## 2. Build & publish

```powershell
dotnet publish CampingRohani -c Release -o ..\publish
```

Produces a self-contained-framework-dependent bundle in `publish\`.

## 3. Hosting options

### 3.1 Windows + IIS (typical for this project)

1. Install the **.NET 8 Hosting Bundle** and IIS.
2. Create a site pointing at `publish\`; app pool = No Managed Code.
3. Install the ASP.NET Core HTTPS certificate for the site binding.
4. Grant the app pool identity read/write to `publish\` (logs + proof uploads folder).

### 3.2 Linux + systemd

```ini
[Service]
WorkingDirectory=/var/www/campingrohani
ExecStart=/usr/bin/dotnet /var/www/campingrohani/CampingRohani.dll
Restart=always
```

Reverse-proxy with nginx/Caddy + Let's Encrypt for HTTPS.

⚠ **Behind any reverse proxy (nginx, Caddy, Cloudflare), configure forwarded headers first** — not in
the code yet. Without it every visitor appears to have the proxy's IP address and they all share one
rate limit. Add `UseForwardedHeaders` before the other middleware and trust only the proxy's address.

**Keep Data Protection keys between deploys** (`PersistKeysToFileSystem` if the host doesn't).
If they are lost, staff are signed out and participants must use Cek Pendaftaran again.

### 3.3 Docker (optional)

`Dockerfile` with `mcr.microsoft.com/dotnet/aspnet:8.0`, plus a MySQL container; compose file
for the pair. Not required for a community scale.

## 4. Configuration & secrets

| Setting | How to supply |
|---|---|
| `ConnectionStrings:DefaultConnection` | Environment variable / secret manager — **never** in config files |
| Apps Script import token | Environment variable `Integration__ImportToken` |
| Master seed password | Environment variable, forced change on first login |
| Time zone | Set `TZ=Asia/Jakarta` on the host so H-14/H-7 math matches committee time (BR-06) |

## 5. Database

1. Create schema: `CREATE DATABASE app_data CHARACTER SET utf8mb4;`
2. Apply migrations on deploy: `dotnet ef database update` (or run
   `dbContext.Database.Migrate()` in a controlled release step).
3. **Reconcile drift first:** model/migrations/live DB are currently out of sync
   ([Data Model §4](02-Data-Model.md)) — regenerate a clean migration before the first
   production deploy.
4. Seed event data via the admin UI (Master): camps (prices: SD 350.000 / SMP 250.000 /
   Mahasiswa 350.000; deadline; WA links; **`CampCode`**, e.g. `TGMH27` — [Data Model §6](02-Data-Model.md)), regions, contact persons + bank accounts, transport
   sections (cost + markup, capacity, PIC), user accounts.
5. **Backup:** nightly `mysqldump` (or host backup); test restore at least once before the event.

## 6. Google Form / Apps Script deployment

1. Bind the Apps Script project to the event's Sheet (or standalone + form id).
2. Set Script Properties: `API_URL`, `IMPORT_TOKEN`, `REGISTRATION_DEADLINE`, last-row cursor.
3. Install time-driven triggers: import (hourly), form auto-close (hourly near deadline),
   transport payment job (per committee process).
4. Run one manual import and review flagged conflicts with an Admin before enabling the schedule.

## 7. Pre-event checklist (2 weeks before)

- [ ] Phase 0 security fixes shipped ([Security doc](07-Security-Hardening.md)).
- [ ] Every camp has the right `CampCode` before registration opens (it can't change afterwards).
- [ ] Camps, prices, deadlines, regions, CPs, transport sections, WA links configured.
- [ ] Master/Admin/Suster/PIC accounts created; Master password changed.
- [ ] Registration test end-to-end (register → pay → upload proof → verify → recap) by 3 people.
- [ ] Deadline auto-close tested on staging (web + GForm).
- [ ] Refund rule test: simulate cancellations at ≥H-14 and ≤H-7.
- [ ] Backups scheduled + restore tested; monitoring/alerting on (health check + error logs).
- [ ] Rate limits tuned so real parents are not blocked.

## 8. D-day & post-event

- D-day: transport PICs use the boarding lists; committee watches the funds recap live.
- After the event: export all recaps + participant lists (FR-19) and archive;
  close registrations; keep proofs 30 days (NFR-10), then per committee retention policy;
  rotate the Apps Script token.
