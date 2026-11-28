# UC-05 — Payment Verification & Fund Recording

| | |
|---|---|
| **Actors** | Admin (Master), System |
| **Trigger** | A new payment proof arrives (status `Pending`) |
| **Preconditions** | Payment exists with a proof image |
| **Postconditions** | Payment is `Success` (funds recorded) or `Rejected`; recaps update immediately; action is audited |
| **Business rules** | BR-10 (status flow), FR-10, FR-18 (audit), G-1 (complete fund recording) |

```mermaid
flowchart TD
    subgraph D["Admin / Master"]
        D1(["Open verification queue"]) --> D2["Select a pending payment"]
        D2 --> D3["Open proof viewer (zoomable)"]
        D3 --> D4["Compare: name, amount,<br/>bank/CP account, date"]
        D5{"Proof matches the<br/>declared transfer?"}
        D6["Click 'Approve'"]
        D7["Click 'Reject' + write reason"]
    end

    subgraph Y["System"]
        A1["Set status = Verified,<br/>then Success"]
        A2["Record verifier + timestamp (audit)"]
        A3["Update fund recap instantly"]
        A4["Set status = Rejected,<br/>store reason"]
        A5["Notify user: payment verified<br/>(and WA group reminder, UC-10)"]
        A6["Notify user: rejected with reason,<br/>allow resubmission (UC-04)"]
    end

    D4 --> D5
    D5 -- "Yes" --> D6 --> A1 --> A2 --> A3 --> A5
    D5 -- "No" --> D7 --> A4 --> A6
```

**Notes**

- This is the core answer to meeting point 1: every received fund gets a verified record, so nothing is lost.
- Verification is manual in the MVP (no bank API). Statuses extend the existing enum `Pending / Verified / Success` with `Rejected` (see Documentation 02).
