# ADR-0001: Enforce composite uniqueness with an alternate key, use the plugin as a validation layer

- **Status:** Accepted
- **Date:** 2026-12-14

## Context

The table `sample_identificationcode` must not contain two records with the
same combination of `sample_type` and `sample_account`. The original
implementation was a plugin that queried for an existing record and threw an
exception. Review found that:

- a query followed by an insert is not atomic: two concurrent requests can
  both find nothing and both insert;
- updates were not checked, so the rule could be bypassed by editing a record;
- the in-app notification it created was rolled back together with the
  rejected operation whenever the step ran inside the database transaction.

Dataverse offers several mechanisms for this rule:

| Mechanism | Guarantee | User experience |
| --- | --- | --- |
| Alternate key | Unique index, enforced for every channel (UI, Web API, import, integrations, concurrent requests) | Generic platform error message |
| Duplicate detection rule | Advisory; can be bypassed and is not applied to every API call | Standard duplicate dialog in the UI |
| Synchronous plugin | Logical check, not atomic | Custom message, optional notification, configurable |
| Custom API | Not applicable: there is no dedicated business operation to wrap | n/a |

## Decision

1. The **alternate key** on (`sample_type`, `sample_account`) is the
   guarantee of uniqueness.
2. `CompositeKeyUniquenessPlugin` is kept as a **validation and UX layer**
   on top of it: it checks `Create` and `Update` (merging the Target over a
   pre-image), excludes the current record, and raises
   `InvalidPluginExecutionException` with a business message. This exception
   is the only behaviour the plugin guarantees.
3. The **in-app notification is disabled by default**. It is enabled through
   the step configuration (`"enableInAppNotification": true`) and created only
   when `IsInTransaction` is false; otherwise the plugin traces why it did not
   create it.
4. The stage is a per-project choice between two supported options:

   | | PreValidation (10) | PreOperation (20) |
   | --- | --- | --- |
   | Transaction | Outside it for a top-level request; inside it when the request is nested in another transaction | Always inside it |
   | Security checks | Runs **before** privilege checks: a user without create privilege can trigger the query | Runs after them |
   | Cost of a rejection | Lowest: no transaction opened | A transaction is opened and rolled back |
   | Notification | Can persist (top-level requests only) | Never persists |

   PreValidation is the default recommendation when the notification is
   wanted; PreOperation when the check must only ever run for authorised
   callers. Post-operation stages are rejected by the plugin, because the
   query would find the record being saved.

## Alternatives considered

| Option | Why not chosen |
| --- | --- |
| Plugin only | Not atomic; concurrent requests and bulk imports can still create duplicates. |
| Alternate key only | Correct, but the platform message does not explain the business rule nor point to the existing record. Acceptable fallback if the plugin is not deployed. |
| Duplicate detection rules | Advisory only; not a data-integrity control. |
| Run the check in PreOperation with a lock (for example updating a lock record) | Serialises all saves on the table and adds contention for a problem the unique index already solves. |

## Consequences

- Existing duplicates must be cleaned before the alternate key can be
  activated; index creation fails otherwise.
- Integrations receive the plugin's message in the common case and the
  alternate key error in the concurrent case; both must be handled as
  "duplicate".
- The Update step needs a pre-image with the key columns and filtering
  attributes limited to those columns, otherwise it fails with a registration
  message or runs more often than needed.
- The plugin's depth guard is a ceiling (default 8), not `Depth > 1`: records
  created by other automation are checked too.
