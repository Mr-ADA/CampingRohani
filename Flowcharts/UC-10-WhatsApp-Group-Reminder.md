# UC-10 — WhatsApp Group Link & Reminder

| | |
|---|---|
| **Actors** | User (parent/participant), System, (Phase 2: Apps Script) |
| **Trigger** | Registration completed; parents forget to join the WA group (meeting point 7) |
| **Preconditions** | Admin configured the WA group invite link per camp (or region) |
| **Postconditions** | User has the link immediately after registration and is reminded later |
| **Business rules** | BR-13, FR-16 |

```mermaid
flowchart TD
    subgraph U["User / Parent"]
        U1(["Registration confirmed<br/>(UC-01 / UC-02)"]) --> U2["Confirmation screen shows<br/>WA group join button"]
        U2 --> U3["Tap button -> opens WhatsApp<br/>to the group invite link"]
        U4["Later: open dashboard"]
        U5["See 'Join WA group' badge<br/>while not marked joined"]
        U6["Mark 'I have joined' (optional)"]
    end

    subgraph Y["System"]
        C1{"Link configured<br/>for this camp / region?"}
        A1["Show button + link"]
        A2["Hide button, log missing link<br/>for Admin to fix"]
        A3["Show reminder badge on dashboard"]
        A4["Clear badge when marked joined"]
    end

    subgraph G["Phase 2 — Google Apps Script"]
        G1["Scheduled job before D-day:<br/>send reminder message<br/>(WA link + important dates)"]
    end

    U2 --> C1
    C1 -- "Yes" --> A1 --> U3
    C1 -- "No" --> A2
    U4 --> A3 --> U5 --> U6 --> A4
    G1 -. optional .-> U5
```

**Notes**

- Phase 1 is deliberately simple (button + badge). The automated WhatsApp reminder is Phase 2 per PRD §11.
- "Mark joined" is a self-declaration to stop the reminder; it does not need WhatsApp API integration.
