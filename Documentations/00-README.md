# Camping Rohani — Software Documentation

Documentation index for the **CampingRohani** web application (ASP.NET Core 8, Razor Pages,
EF Core 8 + MySQL). The documents below describe the current codebase, the target design from
the [PRD](../PRD/PRD-CampingRohani.md), and how to run, extend, secure, and deploy the system.

## Document map

| # | Document | Contents |
|---|---|---|
| 01 | [Architecture Overview](01-Architecture-Overview.md) | Tech stack, project layout, layer mapping, current request flows, known issues, target (hybrid) architecture |
| 02 | [Data Model](02-Data-Model.md) | Current entities, enums, relationships (ER diagram), ID generation, known model issues, planned schema changes |
| 03 | [Roles, Authentication & Authorization](03-Roles-Authentication-Authorization.md) | Role matrix (Master/Admin/Suster/Transport PIC/User), proposed auth design, route protection |
| 04 | [Google Forms / Sheets / Apps Script Integration](04-Google-Forms-Sheets-Apps-Script-Integration.md) | Hybrid intake channel, field mapping, sync design, auto-close, transport payment script |
| 05 | [Developer Guide](05-Developer-Guide.md) | Prerequisites, build/run, migrations, conventions, known-bug checklist, how to add features, testing |
| 06 | [User Guide](06-User-Guide.md) | Walkthroughs per role: User/Parent, Suster, Admin, Master, Transport PIC + FAQ |
| 07 | [Security Hardening](07-Security-Hardening.md) | All known vulnerabilities with fixes and status, pre-launch security checklist |
| 08 | [Deployment Guide](08-Deployment-Guide.md) | Environments, publish, IIS/Linux, database, GForm/Apps Script deployment, backups, event checklist |

## Related documents

- [PRD — Camping Rohani](../PRD/PRD-CampingRohani.md) — requirements source of truth (v0.1, draft).
- [Flowcharts](../Flowcharts/README.md) — 12 use-case flowcharts (Mermaid).
- [notes-me.md](../notes-me.md) — earlier read-only codebase analysis this documentation is based on.

## Status conventions

Each document marks items as **Current** (exists in code today), **Planned** (target design per
PRD), or **Open issue** (known bug/risk). Feature references use the PRD IDs
(`FR-xx`, `BR-xx`, `OQ-xx`) and meeting-minute references (`M-1`…`M-16`).
