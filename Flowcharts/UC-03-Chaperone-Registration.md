# UC-03 — Chaperone (Pendamping) Registration (SD Camp)

| | |
|---|---|
| **Actors** | User (parent/chaperone), Admin, System |
| **Trigger** | The SD camp requires a chaperone (meeting point 11) |
| **Preconditions** | SD camp is configured; chaperone fee and ratio decided (PRD OQ-7) |
| **Postconditions** | Chaperone registered as its own participant type with own fee and optional transport seat; linked to SD participant(s) |
| **Business rules** | BR-09, FR-04 |

```mermaid
flowchart TD
    subgraph U["User (parent / chaperone)"]
        U1(["Start"]) --> U2{"Registering for<br/>SD camp?"}
        U2 -- "No" --> U3["Normal participant flow (UC-01)"]
        U2 -- "Yes" --> U4["Select participant type:<br/>'SD Participant' or 'Chaperone'"]
        U4 --> U5["Fill data + choose transport section"]
        U5 --> U6["Submit"]
    end

    subgraph Y["System"]
        C1{"Chaperone chosen?"}
        A1["Apply chaperone fee<br/>(separate price rule)"]
        A2["Apply SD participant fee (Rp350.000)"]
        A3["Create registration with<br/>type flag (Chaperone / SD)"]
        A4["Show confirmation<br/>(UC-04 payment follows)"]
    end

    subgraph D["Admin"]
        D1["Review unlinked SD participants"]
        D2["Link chaperone to SD participant(s)"]
        D3["Chaperone appears in recaps<br/>and gets transport seat"]
    end

    U6 --> C1
    C1 -- "Yes" --> A1
    C1 -- "No" --> A2
    A1 --> A3
    A2 --> A3
    A3 --> A4 --> D1 --> D2 --> D3
```

**Notes**

- Whether the parent selects the chaperone link themselves or Admin does it after registration is a UI decision; this flowchart shows the Admin-assignment variant with self-selection possible at U4.
- Chaperone fee and ratio are open questions (OQ-7) until the committee decides.
