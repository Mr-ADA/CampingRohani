# UC-07 — Automatic Registration Closure

| | |
|---|---|
| **Actors** | System (web app), Google Apps Script, Master/Admin |
| **Trigger** | Scheduled check runs, or any registration attempt arrives |
| **Preconditions** | Each camp has a registration deadline configured |
| **Postconditions** | Camp closed at deadline on all channels; late registrations rejected; manual overrides audited |
| **Business rules** | BR-08, FR-06, FR-20 |

```mermaid
flowchart TD
    subgraph T["Trigger"]
        T1(["Scheduled check<br/>(hosted service / daily script)"])
        T2(["Any registration attempt<br/>(web or GForm import)"])
    end

    subgraph Y["System (web app)"]
        C1{"Now >= camp deadline?"}
        A1["Set IsRegistrationOpen = false"]
        A2["Reject new web registrations<br/>with 'registration closed' message"]
        A3["Stop GForm imports for this camp"]
        A4["Notify Admins: camp closed"]
        A5["Log closure (audit)"]
    end

    subgraph G["Google Apps Script"]
        G1["Scheduled trigger checks deadline"]
        G2["Close the Google Form<br/>(setAcceptingResponses(false))"]
        G3["Log closure to sheet / app"]
    end

    subgraph D["Master / Admin"]
        D1["Manual reopen / close<br/>(emergency cases)"]
        D2["Audit entry records who and why"]
    end

    T1 --> C1
    T2 --> C1
    C1 -- "No" --> E1["Keep accepting"]
    C1 -- "Yes" --> A1 --> A2
    A1 --> A3 --> A4 --> A5
    G1 --> C1G{"Deadline reached?"}
    C1G -- "Yes" --> G2 --> G3
    C1G -- "No" --> G4["Wait for next trigger"]
    D1 --> D2 --> A1
```

**Notes**

- The web check (`C1`) also runs on every registration POST, so closure is instant even if the scheduled job is late.
- The Apps Script leg covers the GForm channel (M-5): the form itself is closed so it stops collecting responses.
