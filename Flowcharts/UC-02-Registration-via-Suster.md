# UC-02 — Registration via Suster (Proxy)

| | |
|---|---|
| **Actors** | Suster, System (web app) |
| **Trigger** | A participant/parent asks a Suster to register them (meeting point 13) |
| **Preconditions** | Suster has a valid account (role = Suster) |
| **Postconditions** | Registration created with `Registrar = Suster`; visible in the Suster's own list and in admin recaps |
| **Business rules** | BR-12 (registrar tagging), FR-03 |

```mermaid
flowchart TD
    subgraph S["Suster"]
        S1(["Login as Suster"]) --> S2["Open Suster dashboard"]
        S2 --> S3["Click 'Register participant'"]
        S4["Fill participant data on behalf of<br/>the participant / parent"]
        S5["Submit registration"]
        S8["View own registrant list<br/>with payment status"]
        S9["Remind participant about payment<br/>and WA group (UC-10)"]
    end

    subgraph Y["System (web app)"]
        C1{"Camp open and<br/>before deadline?"}
        C2{"Input valid?"}
        A1["Create Participant, Registration,<br/>Payment placeholder with<br/>Registrar = Suster (transaction)"]
        A2["Add to Suster's registrant list"]
        A3["Show error / camp-closed notice"]
    end

    S5 --> C1
    C1 -- "No" --> A3 --> S4
    C1 -- "Yes" --> C2
    C2 -- "No" --> A3 --> S4
    C2 -- "Yes" --> A1 --> A2 --> S8 --> S9
```

**Notes**

- The Suster never sees registrations of other Susters (permission matrix in PRD §4).
- Payment and proof upload for a Suster-registered participant follows UC-04; the Suster may assist but the upload is tied to the participant's registration.
