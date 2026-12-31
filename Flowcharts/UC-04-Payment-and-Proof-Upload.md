# UC-04 — Payment (DP / Early Bird / Full / Transport) + Proof Upload

| | |
|---|---|
| **Actors** | User, System |
| **Trigger** | User reached the payment page after registration (or reopens it later) |
| **Preconditions** | Registration exists with a `NotPaid` placeholder payment; this browser just registered or passed Cek Pendaftaran (code + phone) |
| **Postconditions** | Payment record of the selected type is saved with an uploaded proof and status `Pending` |
| **Business rules** | BR-03…BR-05 (payment types, DP, early bird), BR-10 (one proof per payment), FR-08, FR-09 |

```mermaid
flowchart TD
    subgraph U["User / Parent"]
        U1(["Open payment page"]) --> C0
        U0["Cek Pendaftaran:<br/>enter code + phone"]
        U2["Select payment type:<br/>DP / Early Bird / Full / Transportation"]
        U2 --> U3["System shows amount due<br/>and bank account (CP)"]
        U3 --> U4["Transfer the money via<br/>bank / e-wallet"]
        U4 --> U5["Tap 'Upload proof'"]
        U6["Choose photo: camera or gallery"]
        U7["Preview and confirm upload"]
        U10["See 'Pending verification' confirmation"]
    end

    subgraph Y["System"]
        C0{"Browser has access to<br/>this registration?"}
        C1{"Amount computed by<br/>pricing engine?"}
        C2{"File valid?<br/>(JPG/PNG, max 5 MB)"}
        A1["Compress image on device"]
        A2["Save proof with random filename<br/>outside wwwroot"]
        A3["Set payment status = Pending,<br/>type = selected"]
        A4["Show error: wrong amount displayed"]
        A5["Show error: invalid file,<br/>offer retry"]
    end

    C0 -- "No" --> U0 --> C0
    C0 -- "Yes" --> U2
    U2 --> C1
    C1 -- "No" --> A4 --> U2
    C1 -- "Yes" --> U3
    U5 --> U6 --> A1 --> U7 --> C2
    C2 -- "No" --> A5 --> U6
    C2 -- "Yes" --> A2 --> A3 --> U10
```

**Notes**

- **Resubmission path:** if an admin rejects the payment (UC-05), the user gets a reason and the same flow runs again; the new proof replaces the old one and status returns to `Pending`.
- The Google Apps Script transport-payment option (M-16.2) writes into the same payment records; the web app validates its input (see UC-12).
