# UC-09 — Recaps & Reports (Master, Suster, Transport, Funds)

| | |
|---|---|
| **Actors** | Master, Admin, Suster (own data only), System |
| **Trigger** | User opens the recap/report section (meeting point 12) |
| **Preconditions** | Live data exists in the database |
| **Postconditions** | Recap rendered from live data in < 5 s; exportable |
| **Business rules** | FR-14, FR-19, G-7 |

```mermaid
flowchart TD
    subgraph U["Master / Admin / Suster"]
        U1(["Open 'Recaps' menu"]) --> U2["Choose recap type"]
        U3["Set filters:<br/>camp, region, section, payment status, date"]
        U4["View recap table"]
        U5["Export CSV / Excel"]
        U6["Print recap"]
    end

    subgraph Y["System"]
        C1{"Which recap?"}
        R1["MASTER recap:<br/>camps, regions, CPs, sections,<br/>users, open/close states"]
        R2["SUSTER recap:<br/>registrations per Suster<br/>+ payment status (own data only for Suster)"]
        R3["TRANSPORT recap:<br/>per section: capacity, filled seats,<br/>paid/unpaid fees, revenue vs cost+markup"]
        R4["FUND recap:<br/>per payment type / camp / region / CP,<br/>pending queue, refunds issued"]
        A1["Aggregate live from database<br/>(no manual spreadsheet)"]
        A2["Apply role scope:<br/>Suster sees own registrants only"]
    end

    U2 --> C1
    C1 --> R1 --> A1
    C1 --> R2 --> A2 --> A1
    C1 --> R3 --> A1
    C1 --> R4 --> A1
    A1 --> U3 --> U4
    U4 --> U5
    U4 --> U6
```

**Notes**

- The transport recap is always **split per section** (M-12.1), with one row per section and drill-down to its passenger list (UC-08).
- Funds recap answers M-1: committee members see exactly how much has been received, verified, pending, and refunded.
