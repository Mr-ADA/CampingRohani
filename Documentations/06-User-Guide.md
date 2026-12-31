# 06 — User Guide

Plain-language walkthroughs for each role. The UI is Indonesian; screens follow the
[flowcharts](../Flowcharts/README.md) (UC-01…UC-12).

> **Refund rules at a glance (transport fee):**
> Cancel on/after **H-14** → transport fee refundable · Cancel from **H-7** → transport fee **not**
> refundable · Between H-14 and H-7 → committee decision (TBD). Camp fee / DP refund policy: TBD.
> See PRD BR-06 / BR-07.

---

## 1. User (participant / parent)

### 1.1 Register
1. Open the website → the home page lists camps (SD / SMP / Mahasiswa) with dates and prices.
2. Click the camp that matches the participant's category.
3. Fill the form: full name, age, region (kota/asal), phone (WA), email, parish, notes.
4. Optionally choose a **transport section** (route + price). If none is chosen, the committee
   can assign one later.
5. Submit → the confirmation screen shows:
   - the fees (camp fee + transport fee, minus early-bird if applicable),
   - the bank account to transfer to (the contact person / CP for your region),
   - the **WA group link — tap it and join now** (parents often forget!).

### 1.2 Pay & upload proof
1. On the payment page, choose the payment type:
   - **DP** — down payment (amount per committee decision),
   - **Early Bird** — discounted payment during the early-bird window,
   - **Full** — full camp fee,
   - **Transportation** — transport fee.
2. Transfer the shown amount to the shown account.
3. Tap **Upload proof** → take a photo (camera) or pick from gallery → confirm.
4. You will see "Waiting for verification". An admin checks every proof.

### 1.3 Check status
- On the home page, open **Cek Pendaftaran** and enter your phone number and registration code
  (e.g. `TGMH27-0001`; capitals and the dash don't matter). From there you can continue to the
  payment page. After 2 hours the payment page asks you to check again.
- Statuses: **Pending** (waiting), **Verified/Success** (accepted), **Rejected** (see
  reason and upload a new proof).

### 1.4 Cancel
1. Open your registration status page → **Cancel registration**.
2. The system shows what you get back based on the date (rules box above).
3. Confirm. The committee processes the refund and contacts you.

---

## 2. Suster

1. Log in with your Suster account → Suster dashboard.
2. **Register a participant** (for someone else): same form as §1.1; the registration is
   recorded under your name as registrar.
3. Your dashboard lists **your registrants only**, with their payment status.
4. Remind registrants who are still `NotPaid`/`Pending` to pay and join the WA group.

## 3. Admin (committee)

1. **Verification queue:** open each `Pending` payment → zoom the proof → check name, amount,
   bank, date → **Approve** (becomes Success) or **Reject** (write the reason; the user is
   notified and may resubmit).
2. **Refunds:** open the refund list → confirm each refund record (amount computed by the
   system from the H-14/H-7 rules) → mark processed.
3. **Transport:** create/edit sections (route, departure, capacity, price = cost + markup,
   PIC). Assign participants without a section. Handle overflow.
4. **Recaps:** master data, Suster, transport (per section), and funds recaps — always live,
   exportable to CSV/Excel.
5. **Registration window:** open/close camps manually (emergency only — normally automatic at
   the deadline).

## 4. Master (event director)

Everything Admin can do, plus:
1. **Master data:** camps (prices, dates, deadline, category), regions, contact persons and
   their bank accounts, WA group links.
2. **Users:** create/disable Admin, Suster, Transport PIC accounts; assign roles.
3. **Audit log:** review who did what (open/close, verifications, refunds, imports).
4. **GForm import:** run "Import now" and resolve flagged conflicts.

## 5. Transport PIC ("orang transport")

1. Log in → you see **only your section**.
2. Passenger list with contact info and transport-payment status.
3. On D-day: mark **boarding** per passenger.
4. Report problems (no-shows, extra passengers) to the committee.

---

## 6. FAQ

| Question | Answer |
|---|---|
| I forgot to join the WA group | The link is on your registration confirmation and on your dashboard badge (UC-10) |
| My proof was rejected | Check the reason on the payment page, transfer correctly if needed, upload a new proof |
| Can I change my transport section? | Yes — ask the committee; admin can move you if the new section has capacity |
| The form says "registration closed" | The deadline passed (automatic closure). Contact the committee for exceptions |
| I registered via the Google Form — where is my data? | It is imported into the same system; use your name/phone on the status page |
