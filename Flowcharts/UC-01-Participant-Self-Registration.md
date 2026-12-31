# UC-01 — Participant Self-Registration (Web)

| | |
|---|---|
| **Actors** | User (participant / parent), System (web app) |
| **Trigger** | User opens the website and chooses a camp |
| **Preconditions** | Camps, regions, prices, and (optionally) transport sections exist in master data |
| **Postconditions** | Participant + Registration + Payment placeholder exist in one transaction; user sees confirmation with fees, payment steps, and WA group link |
| **Business rules** | BR-08 (deadline), BR-11 (one registration per participant per camp), FR-02 |

```mermaid
flowchart TD
    subgraph U["User / Parent"]
        S1(["Open website"]) --> S2["Browse camp list with prices and open/closed status"]
        S2 --> S3["Select a camp"]
        S4["Fill participant data:<br/>name, age, category, region, phone, email, parish"]
        S5["Choose transport section (optional)"]
        S6["Submit registration"]
        S7["Fix errors and resubmit"]
        S8["Read confirmation:<br/>fees, payment steps, WA group link"]
        S9["Go to payment page (UC-04)"]
    end

    subgraph Y["System (web app)"]
        C1{"Camp exists,<br/>open, and before<br/>deadline?"}
        C2{"Input valid and<br/>section has capacity?"}
        A1["Compute fees:<br/>base price + transport - early bird"]
        A2["Create Participant, Registration,<br/>Payment placeholder (one transaction)"]
        A3["Show confirmation + WA group link"]
        A4["Show camp-closed notice"]
        A5["Show validation errors"]
        C3{"Same name + phone already<br/>registered for this camp?"}
        A6["Show 'already registered'<br/>+ link to Cek Pendaftaran"]
    end

    S3 --> C1
    C1 -- "No" --> A4 --> S2
    C1 -- "Yes" --> S4
    S4 --> S5 --> S6
    S6 --> C2
    C2 -- "No" --> A5 --> S7 --> S6
    C2 -- "Yes" --> C3
    C3 -- "Yes" --> A6
    C3 -- "No" --> A1 --> A2 --> A3 --> S8 --> S9
```

**Notes**

- C1 runs when the form opens and again on submit.
- C3: siblings may share a phone number, because the name must match too. The message never shows the existing registration code.
- The deadline check (C1) is server-side; hiding the button in the UI is not sufficient.
- Fee computation (A1) never accepts a user-typed price (FR-07).
- If the user chooses no transport section, the transport fee is simply excluded; Admin can assign a section later (UC-08).
