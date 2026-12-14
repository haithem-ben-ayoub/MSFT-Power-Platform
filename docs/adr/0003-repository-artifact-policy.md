# ADR-0003: Keep binaries, packaged apps and customer-derived material out of the repository

- **Status:** Accepted
- **Date:** 2026-12-14

## Context

Before this decision, the repository stored:

- third-party tools and solutions (XrmToolBox, Ribbon Workbench, Dataverse
  REST Builder, an icon solution of unknown licence), about 22 MB;
- about twenty canvas apps as legacy `.msapp` packages, some over 15 MB
  because of embedded videos;
- material from employer and client environments: environment URLs, record
  identifiers, user e-mail addresses, branded templates and a delivery
  presentation;
- IDE and build output (`.vs/`, `obj/`).

Binary packages cannot be reviewed in a pull request, raise licensing
questions when redistributed, and can embed data (connections, environment
URLs, e-mail addresses) that is invisible until the package is unzipped.

## Decision

1. **No third-party binaries.** Tools are listed in
   [`tooling/README.md`](../../tooling/README.md) with links to their official
   sources, and installed by script (`winget`, `dotnet tool`, `pac tool`).
2. **No `.msapp` or solution packages.** Canvas logic worth sharing is
   documented as Power Fx in Markdown
   ([`src/canvas-apps`](../../src/canvas-apps/)). New canvas work is kept in
   source form through the Power Platform Git integration or `*.pa.yaml`.
3. **No customer- or employer-derived content.** Samples use the neutral
   `sample_` prefix, placeholders such as `https://<org>.crm.dynamics.com`
   and `example.com` addresses.
4. **Automated enforcement.** The `hygiene` workflow fails on build output,
   binary extensions, files over 5 MB, concrete Dataverse/SharePoint/tenant
   host names and non-example e-mail addresses, and runs gitleaks on the tree.

## Alternatives considered

| Option | Why not chosen |
| --- | --- |
| Keep the binaries with a licence notice | Does not solve review, size or hidden-data problems; some licences were unknown. |
| Store packages in Git LFS | Moves the size problem, not the review and confidentiality problems. |
| Publish packages as GitHub release assets | Acceptable later for artifacts built by CI from source in this repository; not for third-party or customer material. |
| Unpack canvas apps with `pac canvas unpack` | The command is deprecated and its source format (`*.fx.yaml`) is retired. |

## Consequences

- The repository no longer offers ready-to-import apps; readers get
  reviewable patterns instead.
- Removing files from the current tree does not remove them from Git history.
  Purging history requires a separate operation decided by the repository
  owner.
- External links to the former folders (with spaces in their names) are
  broken.
