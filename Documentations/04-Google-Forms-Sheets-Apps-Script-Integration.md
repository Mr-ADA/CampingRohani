# 04 — Google Forms / Sheets / Apps Script Integration (Hybrid)

Meeting decision (M-16): **hybrid** — a custom website for registration + Google Apps Script
for transport payment, while the **existing Google Form stays** as a registration channel
(M-3, M-10). This document specifies how the three pieces talk to each other.

## 1. Architecture

```mermaid
flowchart LR
    GF["Google Form<br/>(existing)"] --> SH["Google Sheets<br/>(responses)"]
    SH --> AS["Google Apps Script<br/>(bound project)"]
    AS -->|"import (idempotent, authenticated)"| APP["ASP.NET Core app<br/>(source of truth)"]
    APP --> DB[("MySQL")]
    AS -->|"FormApp: close form at deadline"| GF
    AS -->|"transport payment records"| APP
```

**Principle: the web app is the source of truth.** GForm/Sheets/Apps Script only *propose*
data; the app validates everything (deadline, duplicates, roles) before writing.

## 2. Channel comparison

| Aspect | Web app (primary) | Google Form (intake) |
|---|---|---|
| Deadline enforcement | server-side, instant | Apps Script closes the form (FR-20) |
| Fee calculation | automatic (FR-07) | none — app computes at import |
| Payment proof | built-in upload (FR-09) | not applicable |
| Familiarity | new | already used by the community (M-3) |
| Offline / link sharing | requires hosting | easy to share |

## 3. Field mapping (GForm → app)

Exact mapping depends on the actual GForm; this is the expected default:

| GForm question (TBD) | App field | Required |
|---|---|---|
| Nama lengkap | `Participant.Name` | yes |
| Usia | `Participant.Age` | yes |
| Kategori (SD / SMP / Mahasiswa) | `Camp.ParticipantCategory` → camp selection | yes |
| No. HP / WA | `Participant.Phone` | yes |
| Email | `Participant.Email` | no |
| Paroki / asal | `Participant.Parish` | yes |
| Wilayah / region | `Region.RegionName` → `RegionId` | yes |
| Section transport | `TransportSection` (planned) | no |
| Catatan | `Participant.AdditionalDescription` | no |

⚠ The real GForm must be attached to this document (PRD "minta GForm pendaftaran", M-10) before
Phase 2; the mapping table is then frozen in a config file.

## 4. Sync design (import)

1. **Trigger:** time-driven Apps Script (hourly during the campaign, then daily) + manual
   "Import now" button for Admin.
2. **Scope:** rows since the last processed row id (store cursor in Script Properties).
3. **Idempotency:** each row's form-response id is stored on the created `Registration`
   (`GformRowId`); re-import of the same row is skipped (BR-11).
4. **Dedupe:** match by normalized name + phone (+ email if present):
   - exact match → skip or update newer data (admin choice);
   - no match → create Participant + Registration with `Registrar = GForm`;
   - ambiguous (same phone, different name, or vice versa) → **flag for Admin review** (UC-12).
5. **Transport:** the app assigns/checks the chosen section and its capacity; conflicts flagged.
6. **Auth:** the import endpoint requires a shared secret (API token) stored in the app's
   configuration and in Script Properties — never in code (Security doc).

## 5. Auto-close the Google Form (FR-20)

The GForm cannot close itself (M-5), so the script does it on schedule:

```javascript
function closeRegistrationForms() {
  const deadline = new Date(PropertiesService.getScriptProperties()
      .getProperty('REGISTRATION_DEADLINE'));
  if (new Date() >= deadline) {
    FormApp.getActiveForm().setAcceptingResponses(false); // or openById(id)
    Logger.log('Form closed at ' + new Date());
  }
}
```

- Install a time-driven trigger (e.g., every hour) a few days before the deadline.
- The web app additionally enforces the deadline on every request (UC-07), so the two channels
  can never disagree for long.

## 6. Transport payment via Apps Script (M-16.2)

Scope (proposal): the script reads a committee-maintained "transport payment" sheet and writes
**transport payment confirmations** into the app (create `Payment` records of type
`Transportation` with status `Pending` for admin verification). It must **not** bypass the
verification workflow (BR-10) and must not invent amounts — the app recomputes the transport fee
per section (BR-02).

Alternative accepted in the PRD: transport payments go through the normal web payment page and
the script only generates reminders/recaps.

## 7. Security & limits

- API token per environment; rotate before and after the event.
- Script runs as the form owner — share access minimally (no public editing of the script).
- Google quotas (trigger frequency, execution time) are generous for this scale, but keep the
  import incremental (cursor-based) to stay fast.
- Time zone: pin `Asia/Jakarta` in script settings and app configuration to keep H-14/H-7 math
  consistent (BR-06).

## 8. Failure handling

| Failure | Behavior |
|---|---|
| Import partially applied | Idempotent by row id — rerun is safe |
| Script down during deadline | Web app still blocks registrations; form closed at next trigger |
| Duplicate GForm + web registration by same person | Flagged for Admin; earliest wins unless Admin merges |
| Token leaked | Rotate token, check audit log for unauthorized imports |
