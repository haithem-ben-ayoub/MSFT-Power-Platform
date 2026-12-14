# Security policy

## Scope

This repository contains reference patterns, samples and documentation for
Microsoft Power Platform and Dataverse. Nothing in it is operated as a hosted
service, and no component is published as a supported product.

The policy covers:

- Source code under `src/` (Dataverse plugins, web resources, samples).
- Scripts under `tooling/`.
- GitHub Actions workflows under `.github/workflows/`.

## Reporting a vulnerability

Please **do not open a public issue** for a security problem.

Use GitHub private vulnerability reporting instead: open the repository's
**Security** tab and select **Report a vulnerability**. Include:

- the affected file or component and the commit you looked at;
- a description of the issue and its impact;
- steps to reproduce, if relevant.

Reports are handled on a best-effort basis. There is no service-level
agreement, because this is a personal reference repository.

## Sensitive data

The repository must not contain credentials, environment URLs, tenant or
organisation identifiers, personal data, or customer-specific logic. The
`hygiene` workflow enforces part of this rule automatically. If you spot
something that slipped through, report it privately as described above.
