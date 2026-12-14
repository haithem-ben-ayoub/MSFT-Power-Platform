# Canvas apps: Power Fx patterns

**Status:** Reference Pattern (documentation only).

This folder documents Power Fx patterns taken from the canvas apps that were
previously published in this repository. The apps themselves are **not** included: the legacy
`.msapp` packages were opaque binaries, several were tied to employer or client
environments, and the others were training exercises (see
[ADR-0003](../../docs/adr/0003-repository-artifact-policy.md)).

Each pattern quotes the original formulas as they were written, then adds
review notes: limits, defects found during the review, and the current
recommended form where the platform has changed. Nothing is presented as a
feature of an app unless the formula exists in the source.

| Pattern | What it shows |
| --- | --- |
| [Bulk edit with change tracking](patterns/bulk-edit-forall-patch.md) | Saving only the rows edited in a gallery with `ForAll` + `Patch`, plus error-handling and batching notes. |
| [Optional multi-criteria filter](patterns/conditional-filter.md) | Toggle-gated `Filter` combining a multi-select and a text search, with the delegation caveat. |
| [Deep link to a screen](patterns/deep-link-start-screen.md) | Routing from a URL parameter, migrated from `App.OnStart` to `App.StartScreen`. |

## Source control for new canvas apps

For new work, keep canvas apps inside a Dataverse solution and use the Power
Platform Git integration or the `*.pa.yaml` source format, so that formulas are
reviewable in pull requests. `pac canvas pack`/`unpack` is deprecated and was
not used here.
