# Flowcharts — Camping Rohani

Flowcharts for the Camping Rohani system, split by use case, based on the
[PRD](../PRD/PRD-CampingRohani.md). Each file contains one use case with actors, trigger,
preconditions, postconditions, and a **Mermaid** `flowchart` diagram.

## How to view / edit

- **VS Code:** install the *Markdown Preview Mermaid Support* or *Mermaid Editor* extension.
- **GitHub / GitLab:** the diagrams render automatically in the file preview.
- **Online:** paste the `mermaid` code block into <https://mermaid.live>.

## Legend

| Shape | Meaning |
|---|---|
| `[ ]` rectangle | Action / step |
| `{ }` diamond | Decision |
| `( )` rounded | Start / End |
| `subgraph` | Actor (swimlane) |
| `-->` solid arrow | Normal flow |
| `-->|text|` labelled arrow | Conditional branch |

## Use-case index

| Use case | Actors | PRD refs | File |
|---|---|---|---|
| UC-01 Participant self-registration (web) | User, System | FR-02, BR-08, BR-11 | [UC-01](UC-01-Participant-Self-Registration.md) |
| UC-02 Registration via Suster (proxy) | Suster, System | FR-03, BR-12 | [UC-02](UC-02-Registration-via-Suster.md) |
| UC-03 Chaperone (pendamping) registration | User, Admin, System | FR-04, BR-09 | [UC-03](UC-03-Chaperone-Registration.md) |
| UC-04 Payment (DP / Early Bird / Full / Transport) + proof upload | User, System | FR-08, FR-09, BR-10 | [UC-04](UC-04-Payment-and-Proof-Upload.md) |
| UC-05 Payment verification & fund recording | Admin, System | FR-10, BR-10, G-1 | [UC-05](UC-05-Payment-Verification-and-Fund-Recording.md) |
| UC-06 Cancellation & refund (H-14 / H-7 rules) | User, Admin, System | FR-11, BR-06, BR-07 | [UC-06](UC-06-Cancellation-and-Refund.md) |
| UC-07 Automatic registration closure | System, Admin, Apps Script | FR-06, FR-20, BR-08 | [UC-07](UC-07-Automatic-Registration-Closure.md) |
| UC-08 Transport per section (PIC, capacity, passenger list) | Master, Admin, Transport PIC, User, System | FR-12, BR-02 | [UC-08](UC-08-Transport-per-Section.md) |
| UC-09 Recaps & reports (master, Suster, transport, funds) | Master, Admin, Suster, System | FR-14, FR-19, G-7 | [UC-09](UC-09-Recaps-and-Reports.md) |
| UC-10 WA group link & reminder | User, System | FR-16, BR-13 | [UC-10](UC-10-WhatsApp-Group-Reminder.md) |
| UC-11 Master data & user management | Master, Admin, System | FR-17, FR-18, BR-08 | [UC-11](UC-11-Master-Data-and-User-Management.md) |
| UC-12 GForm / Sheets / Apps Script integration | GForm, Sheets, Apps Script, System, Admin | FR-05, FR-20, M-16 | [UC-12](UC-12-GForm-Sheets-AppsScript-Integration.md) |
