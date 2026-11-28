# UC-11 — Master Data & User Management

| | |
|---|---|
| **Actors** | Master (full), Admin (partial), System |
| **Trigger** | Master needs to set up or change camps, regions, CPs, sections, rules, or accounts |
| **Preconditions** | Master/Admin authenticated |
| **Postconditions** | Master data changed with audit entry; changes take effect for new registrations |
| **Business rules** | FR-17, FR-18, BR-08; permission matrix in PRD §4 |

```mermaid
flowchart TD
    subgraph M["Master / Admin"]
        M1(["Open management dashboard"]) --> M2{"What to manage?"}
    end

    subgraph Y["System"]
        A1["CAMPS: name, category, dates,<br/>base price, deadline,<br/>open/close (manual override)"]
        A2["REGIONS: name, CP assignment"]
        A3["CONTACT PERSONS: name, phone,<br/>bank account details"]
        A4["TRANSPORT SECTIONS: route, capacity,<br/>price (cost+markup), PIC (UC-08)"]
        A5["WA GROUP LINKS per camp/region"]
        A6["USERS: create/disable Master, Admin,<br/>Suster, Transport PIC accounts"]
        C1{"Allowed for this role?"}
        A7["Apply change + save"]
        A8["Write audit entry:<br/>actor, time, change, record id"]
        A9["Show 'not allowed'"]
    end

    M2 --> A1
    M2 --> A2
    M2 --> A3
    M2 --> A4
    M2 --> A5
    M2 --> A6
    A1 --> C1
    A2 --> C1
    A3 --> C1
    A4 --> C1
    A5 --> C1
    A6 --> C1
    C1 -- "No" --> A9
    C1 -- "Yes" --> A7 --> A8
```

**Notes**

- Admin can edit transport sections and contact persons but not camps, pricing rules, or accounts (final split TBD by the committee — PRD §4).
- Manual open/close of a camp is the emergency escape hatch for UC-07 and is always audited.
