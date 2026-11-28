# UC-12 — GForm / Sheets / Apps Script Integration (Hybrid)

| | |
|---|---|
| **Actors** | Google Form, Google Sheets, Google Apps Script, System (web app), Admin |
| **Trigger** | A submission arrives in the existing GForm, or the scheduled Apps Script job runs |
| **Preconditions** | GForm/Sheets structure matches the agreed field mapping; Apps Script has access to the web app import endpoint |
| **Postconditions** | GForm data lands in the database idempotently; form auto-closes at deadline; transport payments can be recorded via Apps Script; web app remains source of truth |
| **Business rules** | FR-05, FR-20, BR-11 (dedupe), M-16 |

```mermaid
flowchart TD
    subgraph F["Google Form (existing, M-10)"]
        F1["Participant submits form"]
    end

    subgraph H["Google Sheets"]
        H1["Response row appended"]
    end

    subgraph S["Google Apps Script"]
        S1["Scheduled job runs<br/>(e.g., hourly / daily)"]
        S2["Read new rows since last run"]
        S3["Validate fields<br/>(required, format)"]
        S4["Call web app import endpoint<br/>(idempotent, keyed by form row id)"]
        S5["Deadline job: close form<br/>(setAcceptingResponses(false)) — UC-07"]
        S6["Transport payment job (M-16.2):<br/>record / confirm transport payments"]
        S7["Write sync log to sheet"]
    end

    subgraph W["System (web app — source of truth)"]
        C1{"Row already imported?"}
        C2{"Matches existing registration<br/>(name + phone + email)?"}
        A1["Skip (idempotent)"]
        A2["Create Participant + Registration,<br/>Registrar = GForm"]
        A3["Update existing record if newer"]
        A4["Flag conflict for Admin review"]
        A5["Validate script input;<br/>reject invalid writes"]
    end

    subgraph D["Admin"]
        D1["Review conflicts and<br/>flagged rows"]
        D2["Resolve manually"]
    end

    F1 --> H1 --> S1 --> S2 --> S3 --> S4 --> C1
    C1 -- "Yes" --> A1
    C1 -- "No" --> C2
    C2 -- "Yes" --> A3
    C2 -- "No" --> A2
    C2 -- "Ambiguous" --> A4 --> D1 --> D2
    S5 --> S7
    S6 --> A5 --> S7
```

**Notes**

- The web app is authoritative: the script only *proposes* data; the app validates (deadline, duplicates, roles).
- Sync idempotency is required so re-running the job never duplicates registrations (FR-05).
- Field mapping (GForm questions ↔ app fields) is maintained as a configuration table — see [Documentation 04](../Documentations/04-Google-Forms-Sheets-Apps-Script-Integration.md).
