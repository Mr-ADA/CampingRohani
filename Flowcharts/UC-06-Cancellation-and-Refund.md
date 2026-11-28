# UC-06 — Cancellation & Refund (H-14 / H-7 Rules)

| | |
|---|---|
| **Actors** | User (participant/parent), Admin, System |
| **Trigger** | Participant wants to cancel their registration |
| **Preconditions** | Registration exists; D-day (camp start date) is known |
| **Postconditions** | Registration marked cancelled; refund decision computed by the rules and recorded; refund processed by Admin |
| **Business rules** | BR-06 (transport refundable ≥ H-14, not refundable ≤ H-7), BR-07 (camp fee/DP policy TBD), FR-11 |

```mermaid
flowchart TD
    subgraph U["User / Parent"]
        U1(["Request cancellation"]) --> U2["System shows current refund rules"]
        U3["Confirm cancellation"]
    end

    subgraph Y["System"]
        C1{"Already cancelled?"}
        A1["Compute days to D-day"]
        C2{"Days to D-day"}
        C3{"Camp fee / DP policy<br/>(BR-07, TBD)"}
        A2["Transport refund = full"]
        A3["Transport refund = none"]
        A4["Transport refund = per<br/>open-question rule (OQ-4)"]
        A5["Create refund record<br/>(CancelTransportation / CancelDP / CancelFull)"]
        A6["Mark registration cancelled"]
        A7["Notify Admin to process refund"]
        A8["Tell user: already cancelled"]
    end

    subgraph D["Admin"]
        D1["Review refund record"]
        D2["Process / confirm refund"]
        D3["Audit entry: who, when, amount"]
    end

    U1 --> C1
    C1 -- "Yes" --> A8
    C1 -- "No" --> A1 --> C2
    C2 -- ">= H-14" --> A2
    C2 -- "H-14 ... H-7 (TBD)" --> A4
    C2 -- "<= H-7" --> A3
    A2 --> C3
    A4 --> C3
    A3 --> C3
    C3 --> A5 --> A6 --> A7 --> D1 --> D2 --> D3
    U3 --> A6
```

**Notes**

- The branch "H-14 … H-7" is deliberately TBD: the minutes only define the two endpoints (PRD OQ-4). Until decided, the system defaults to the conservative reading and flags the case for an admin decision.
- Admin may also cancel on behalf of a participant (same path, triggered from the admin panel).
