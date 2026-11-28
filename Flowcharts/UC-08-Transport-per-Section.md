# UC-08 — Transport per Section (PIC, Capacity, Passenger List)

| | |
|---|---|
| **Actors** | Master/Admin, Transport PIC, User, System |
| **Trigger** | Committee needs per-section transportation management (meeting points 12.2, 14) |
| **Preconditions** | Camp exists; transport sections configured |
| **Postconditions** | Sections with capacity and PIC; passengers assigned; per-section passenger lists with payment status; boarding marked on D-day |
| **Business rules** | BR-02 (cost + markup per section), FR-12 |

```mermaid
flowchart TD
    subgraph D["Master / Admin"]
        D1(["Create transport section:<br/>name, regions served, route, departure,<br/>capacity, price (cost + markup), PIC"])
        D2["Publish sections to registration form"]
        D6["Handle overflow:<br/>add capacity or reassign passengers"]
    end

    subgraph U["User / Parent"]
        U1["Select a transport section<br/>at registration (UC-01)"]
    end

    subgraph Y["System"]
        C1{"Section has remaining<br/>capacity?"}
        A1["Assign seat + section to participant"]
        A2["Build per-section passenger list:<br/>name, contact, payment status"]
        A3["Show section as full"]
        A4["Update transport recap:<br/>filled seats, paid/unpaid, revenue"]
    end

    subgraph P["Transport PIC ('orang transport')"]
        P1(["Open own section list only"])
        P2["View passengers + who has paid transport fee"]
        P3["Mark boarding on D-day"]
    end

    D1 --> D2
    U1 --> C1
    C1 -- "Yes" --> A1 --> A2 --> A4
    A2 --> P1 --> P2 --> P3
    C1 -- "No" --> A3 --> D6 --> C1
```

**Notes**

- "Separated per transport" (M-12.1): every list and recap is scoped to exactly one section; the PIC role never sees other sections.
- The transport fee is part of the payment flow (UC-04) and its verification (UC-05); the recap in A4 combines both.
