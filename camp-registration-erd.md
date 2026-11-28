# Camp Registration System: Entity Relationship Specification

> Source: ER diagram (crow's foot notation) with 7 entities.
> Purpose: AI-readable data model spec, to be translated into code (e.g., C# / EF Core, SQL DDL).
> Status: The diagram only contains placeholder attributes (`Item 1..3`). Attributes marked `PROPOSED` were added to make the model implementable and must be confirmed.

---

## 1. Entities

| # | Entity | Description (inferred from name) |
|---|--------|----------------------------------|
| 1 | Participant | A person attending a camp |
| 2 | Registration | A participant's sign-up record for a camp |
| 3 | Transport | Transport option linked to registrations |
| 4 | Camp | A camp event |
| 5 | Region | A geographic region |
| 6 | Payment | Payment record for a registration |
| 7 | Contact Person | Person responsible for coordination (per camp / region) |

### Attributes

Diagram attributes are `Item 1`, `Item 2`, `Item 3` for every entity (placeholders, to be replaced with real fields).

Entities and the keys derived from the relationships:

```yaml
Participant:
  PK: ParticipantId
  FK: [RegionId -> Region]
  attributes: [Item1, Item2, Item3]   # TODO: replace

Registration:
  PK: RegistrationId
  FK: [ParticipantId -> Participant (UNIQUE), CampId -> Camp, TransportId -> Transport]
  attributes: [Item1, Item2, Item3]   # TODO: replace

Transport:
  PK: TransportId
  FK: []
  attributes: [Item1, Item2, Item3]   # TODO: replace

Camp:
  PK: CampId
  FK: []
  attributes: [Item1, Item2, Item3]   # TODO: replace

Region:
  PK: RegionId
  FK: [CampId -> Camp]                # as drawn, see Note A
  attributes: [Item1, Item2, Item3]   # TODO: replace

Payment:
  PK: PaymentId
  FK: [RegistrationId -> Registration (UNIQUE), ContactPersonId -> ContactPerson]
  attributes: [Item1, Item2, Item3]   # TODO: replace

ContactPerson:
  PK: ContactPersonId
  FK: [CampId -> Camp, RegionId -> Region]
  attributes: [Item1, Item2, Item3]   # TODO: replace
```

---

## 2. Relationships (as drawn)

Notation: `||` = exactly one, `|<` = one or many.

| # | Parent (one side) | Child (many side) | Cardinality | FK location | Diagram reading |
|---|-------------------|-------------------|-------------|-------------|-----------------|
| R1 | Transport | Registration | 1 : N | `Registration.TransportId` | `\|\|` at Transport, `\|<` at Registration |
| R2 | Participant | Registration | 1 : 1 | `Registration.ParticipantId` (unique) | `\|\|` on both ends |
| R3 | Camp | Registration | 1 : N | `Registration.CampId` | `\|\|` at Camp, `\|<` at Registration |
| R4 | Camp | Region | 1 : N | `Region.CampId` | `\|\|` at Camp, `\|<` at Region (see Note A) |
| R5 | Registration | Payment | 1 : 1 | `Payment.RegistrationId` (unique) | `\|\|` on both ends |
| R6 | Camp | Contact Person | 1 : N | `ContactPerson.CampId` | `\|\|` at Camp, `\|<` at Contact Person |
| R7 | Region | Contact Person | 1 : N | `ContactPerson.RegionId` | `\|\|` at Region, `\|<` at Contact Person |
| R8 | Contact Person | Payment | 1 : N | `Payment.ContactPersonId` | `\|<` at Payment, no marker at Contact Person (see Note C) |
| R9 | Region | Participant | 1 : N | `Participant.RegionId` | `\|\|` at Region, `\|<` at Participant |

---

## 3. Mermaid ERD

```mermaid
erDiagram
    TRANSPORT      ||--|{ REGISTRATION   : "used by"
    PARTICIPANT    ||--|| REGISTRATION   : "has"
    CAMP           ||--|{ REGISTRATION   : "receives"
    CAMP           ||--|{ REGION         : "contains"
    REGISTRATION   ||--|| PAYMENT        : "paid via"
    CAMP           ||--|{ CONTACT_PERSON : "has"
    REGION         ||--|{ CONTACT_PERSON : "has"
    CONTACT_PERSON ||--|{ PAYMENT        : "handles"
    REGION         ||--|{ PARTICIPANT    : "origin of"

    PARTICIPANT {
        int ParticipantId PK
        int RegionId FK
        string Item1
        string Item2
        string Item3
    }
    REGISTRATION {
        int RegistrationId PK
        int ParticipantId FK
        int CampId FK
        int TransportId FK
        string Item1
        string Item2
        string Item3
    }
    TRANSPORT {
        int TransportId PK
        string Item1
        string Item2
        string Item3
    }
    CAMP {
        int CampId PK
        string Item1
        string Item2
        string Item3
    }
    REGION {
        int RegionId PK
        int CampId FK
        string Item1
        string Item2
        string Item3
    }
    PAYMENT {
        int PaymentId PK
        int RegistrationId FK
        int ContactPersonId FK
        string Item1
        string Item2
        string Item3
    }
    CONTACT_PERSON {
        int ContactPersonId PK
        int CampId FK
        int RegionId FK
        string Item1
        string Item2
        string Item3
    }
```

---

## 4. Machine-Readable Schema (JSON)

```json
{
  "entities": [
    { "name": "Participant",   "pk": "ParticipantId",   "fks": [{ "column": "RegionId", "references": "Region" }] },
    { "name": "Registration",  "pk": "RegistrationId",  "fks": [
        { "column": "ParticipantId", "references": "Participant", "unique": true },
        { "column": "CampId",        "references": "Camp" },
        { "column": "TransportId",   "references": "Transport" } ] },
    { "name": "Transport",     "pk": "TransportId",     "fks": [] },
    { "name": "Camp",          "pk": "CampId",          "fks": [] },
    { "name": "Region",        "pk": "RegionId",        "fks": [{ "column": "CampId", "references": "Camp" }] },
    { "name": "Payment",       "pk": "PaymentId",       "fks": [
        { "column": "RegistrationId",  "references": "Registration", "unique": true },
        { "column": "ContactPersonId", "references": "ContactPerson" } ] },
    { "name": "ContactPerson", "pk": "ContactPersonId", "fks": [
        { "column": "CampId",   "references": "Camp" },
        { "column": "RegionId", "references": "Region" } ] }
  ],
  "relationships": [
    { "id": "R1", "one": "Transport",     "many": "Registration",  "type": "1:N" },
    { "id": "R2", "one": "Participant",   "other": "Registration", "type": "1:1" },
    { "id": "R3", "one": "Camp",          "many": "Registration",  "type": "1:N" },
    { "id": "R4", "one": "Camp",          "many": "Region",        "type": "1:N" },
    { "id": "R5", "one": "Registration",  "other": "Payment",      "type": "1:1" },
    { "id": "R6", "one": "Camp",          "many": "ContactPerson", "type": "1:N" },
    { "id": "R7", "one": "Region",        "many": "ContactPerson", "type": "1:N" },
    { "id": "R8", "one": "ContactPerson", "many": "Payment",       "type": "1:N" },
    { "id": "R9", "one": "Region",        "many": "Participant",   "type": "1:N" }
  ]
}
```

---

## 5. Notes and Ambiguities (confirm before generating code)

- **A. Camp to Region direction.** As drawn, one Camp has many Regions (`Region.CampId`). Semantically it is more common that a Region has many Camps (`Camp.RegionId`). If so, flip R4.
- **B. Participant to Registration is 1:1.** As drawn, a participant can have only one registration. If a participant can join multiple camps, change R2 to 1 : N (remove the unique constraint on `Registration.ParticipantId`).
- **C. Contact Person to Payment.** The Contact Person end has no cardinality marker; interpreted as 1 : N (a contact person handles many payments). Confirm whether `Payment.ContactPersonId` is required or optional.
- **D. Registration to Payment is 1:1.** If partial or installment payments are needed, change to 1 : N.
- **E. Circular reference path.** Participant, Region, Camp and Registration form a loop (Participant to Region to Camp to Registration to Participant). Region can be tied to a participant and to a registration's camp separately, so data consistency (e.g., participant's region vs. camp's region) is not enforced by the schema.
- **F. Attributes are placeholders.** Replace `Item1..3` with real fields (name, dates, amounts, status, etc.) before generating code.

---

## 6. Suggested Instructions for AI Code Generation

When translating this spec into code:

1. Create one class or table per entity in Section 1, using the PK and FK columns in Section 1.
2. Enforce unique constraints on `Registration.ParticipantId` and `Payment.RegistrationId` (1:1 relations).
3. Configure navigation properties from the relationships in Section 2 (collections on the "one" side, a reference on the "many" side).
4. Resolve all items in Section 5 first, or generate code with the current interpretation and mark assumptions with `// TODO`.
5. Use `NOT NULL` for FKs by default (the diagram shows mandatory `||` ends), except `Payment.ContactPersonId`, pending Note C.
